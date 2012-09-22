
#include "i2c.h"
#include <M051Series.h>

static uint8_t *txData_s, *rxData_s;
static unsigned txLen_s, rxLen_s;
volatile int I2Cdrv::devAddr_s = (int)I2Cdrv::NotInitialised;

/*---------------------------------------------------------------------------------------------------------*/
/*  I2CON constant definitions.                                                                            */
/*---------------------------------------------------------------------------------------------------------*/
#define I2C_I2CON_STA_STO_SI        0x38UL /*!< I2CON setting for I2C control bits. It would set STA, STO and SI bits     */
#define I2C_I2CON_STA_STO_SI_AA     0x3CUL /*!< I2CON setting for I2C control bits. It would set STA, STO, SI and AA bits */
#define I2C_I2CON_STA_SI            0x28UL /*!< I2CON setting for I2C control bits. It would set STA and SI bits          */
#define I2C_I2CON_STA_SI_AA         0x2CUL /*!< I2CON setting for I2C control bits. It would set STA, SI and AA bits      */
#define I2C_I2CON_STO_SI            0x18UL /*!< I2CON setting for I2C control bits. It would set STO and SI bits          */
#define I2C_I2CON_STO_SI_AA         0x1CUL /*!< I2CON setting for I2C control bits. It would set STO, SI and AA bits      */
#define I2C_I2CON_SI                0x08UL /*!< I2CON setting for I2C control bits. It would set SI bit                   */
#define I2C_I2CON_SI_AA             0x0CUL /*!< I2CON setting for I2C control bits. It would set SI and AA bits           */
#define I2C_I2CON_STA               0x20UL /*!< I2CON setting for I2C control bits. It would set STA bit                  */
#define I2C_I2CON_AA                0x04UL /*!< I2CON setting for I2C control bits. It would set AA bit                   */


/*---------------------------------------------------------------------------------------------------------*/
/*  I2CLK constant definitions                                                                             */
/*---------------------------------------------------------------------------------------------------------*/
#define I2C_I2CLK_DIV4(x)    ((x)-1)    /*!< I2CLK setting for I2C clock divide. I2C clock = APBCLK / (x*4). 5 <= x <= 256 */

#define _I2C_SET_CONTROL_BITS(u8Ctrl)     (I2C->u32I2CON = I2C_I2CON_EI_Msk | I2C_I2CON_ENS1_Msk | (u8Ctrl))

void I2Cdrv::Init(unsigned clk)
{
	SYSCLK->APBCLK.I2C_EN = 1;

#if 1
	SYS->IPRSTC2.I2C_RST = 1;
	SYS->IPRSTC2.I2C_RST = 0;
#endif

	/* Enable I2C0 Controller */
	I2C->I2CON.ENS1 = 1;

	/* I2C0 clock divider, I2C Bus Clock = PCLK / (4*120) = 100kHz */
	I2C->I2CLK = I2C_I2CLK_DIV4(clk);

	/* Enable I2C0 interrupt and set corresponding NVIC bit */
    I2C->I2CON.EI = 1;
    NVIC_EnableIRQ(I2C0_IRQn);

	devAddr_s = 0;
}

void I2Cdrv::Close()
{
	/* Disable I2C0 interrupt and clear corresponding NVIC bit */
	I2C->u32I2CON = 0;
	NVIC_DisableIRQ(I2C0_IRQn);

	/* Close I2C0 clock */
	SYSCLK->APBCLK.I2C_EN = 0;
}

I2Cdrv::Status I2Cdrv::Transfer(uint8_t devAddr, uint8_t *txData, unsigned txLen, uint8_t *rxData, unsigned rxLen)
{
	if (devAddr_s != 0)
	{
		goto fin;
	}
	__disable_irq();
	{
		if (devAddr_s != 0)
		{
			__enable_irq();
			goto fin;
		}
		devAddr_s = devAddr & 0xFE;
	}
	__enable_irq();
	
	if ((txLen && !txData) ||
		(rxLen && !rxData) ||
		(!txLen && !rxLen))
	{
		devAddr_s = 0;
		return InvalidArgs;
	}

	txLen_s = txLen;
	txData_s = txLen ? txData : 0;
	rxLen_s = rxLen;
	rxData_s = rxLen ? rxData : 0;
	
	_I2C_SET_CONTROL_BITS(I2C_I2CON_STA);
	I2C->I2CTOC.ENTI = 1; // enable timeout counter

fin:
	return GetStatus();
}

// I2C_IRQHandler
void EXTINT18()
{
	unsigned status = I2C->I2CSTATUS & 0xFF;

	if (I2C->I2CTOC.TIF)
	{
		/* Clear I2C0 Timeout Flag */
		I2C->u32I2CTOC = 0; // disable timeout counter
		//I2C->I2CTOC.TIF = 0;
		I2Cdrv::devAddr_s = I2Cdrv::BusTimeout;
	}    
	else
	{
		if (I2Cdrv::devAddr_s <= 0)
		{
			I2C->u32I2CTOC = 0; // disable timeout counter
			_I2C_SET_CONTROL_BITS(I2C_I2CON_SI); // clear int flag
			return;
		}

		/* Status values are hard coded in their hex form as this is how they are referenced in the manual */
		switch (status)
		{
		/* Errors: */
		case 0x38:											/* Arbitration loss    */ 
			{
				I2C->u32I2CTOC = 0; // disable timeout counter
				_I2C_SET_CONTROL_BITS(I2C_I2CON_SI); // clear int
				I2Cdrv::devAddr_s = I2Cdrv::ArbitrationLoss;
			}
			break;
		case 0x00:											/* Bus error    */ 
			{
				I2C->u32I2CTOC = 0; // disable timeout counter
				_I2C_SET_CONTROL_BITS(I2C_I2CON_STO_SI);
				I2Cdrv::devAddr_s = I2Cdrv::BusError;
			}
			break;

		case 0x20:											/* SLA+W has been transmitted and NACK has been received */
		case 0x30:											/* DATA has been transmitted and NACK has been received */
		case 0x48:											/* SLA+R has been transmitted and NACK has been received */
			{
				I2C->u32I2CTOC = 0; // disable timeout counter
				_I2C_SET_CONTROL_BITS(I2C_I2CON_STO_SI);
				I2Cdrv::devAddr_s = I2Cdrv::NoAck;
			}
			break;

		/* Starts: */
		case 0x08:											/* START has been transmitted */
		case 0x10:											/* Repeat START has been transmitted */
			{
				/* Write SLA+R/W to Register I2CDAT */
				unsigned addr = I2Cdrv::devAddr_s;
				if (!txLen_s) // Receive
					addr |= 1;
				I2C->I2CDAT = addr;
				_I2C_SET_CONTROL_BITS(I2C_I2CON_SI);
			}
			break;

		/* Writes: */
		case 0x18:											/* SLA+W has been transmitted and ACK has been received */
			{
				// Must be at least one byte to send if we got this far
				I2C->I2CDAT = *txData_s++;
				--txLen_s;
				_I2C_SET_CONTROL_BITS(I2C_I2CON_SI);
			}
			break;

		case 0x28:											/* DATA has been transmitted and ACK has been received */
			{
				if (txLen_s)
				{
					--txLen_s;
					I2C->I2CDAT = *txData_s++;
					_I2C_SET_CONTROL_BITS(I2C_I2CON_SI);
				}
				else
				{
					// Finished sending. Either RESTART for receive or STOP
					if (rxLen_s)
					{
						_I2C_SET_CONTROL_BITS(I2C_I2CON_STA_SI);
					}
					else
					{
						// Finished
						I2C->u32I2CTOC = 0; // disable timeout counter
						I2Cdrv::devAddr_s = 0;
						_I2C_SET_CONTROL_BITS(I2C_I2CON_STO_SI);
					}
				}
			}
			break;

		/* Receives: */
		case 0x40:											/* SLA+R has been transmitted and ACK has been received */
			{
				--rxLen_s;
				if (rxLen_s) // More after this
					_I2C_SET_CONTROL_BITS(I2C_I2CON_SI_AA);
				else
					_I2C_SET_CONTROL_BITS(I2C_I2CON_SI);
			}
			break;

		case 0x50:											/* DATA has been received and ACK has been returned */
			{
				*rxData_s++ = I2C->I2CDAT;
				--rxLen_s;
				if (rxLen_s) // More after this
					_I2C_SET_CONTROL_BITS(I2C_I2CON_SI_AA);
				else
					_I2C_SET_CONTROL_BITS(I2C_I2CON_SI);
			}
			break;

		case 0x58:											/* DATA has been received and NACK has been returned (stop receiving) */
			{
				// Finished
				I2C->u32I2CTOC = 0; // disable timeout counter
				*rxData_s++ = I2C->I2CDAT;
				_I2C_SET_CONTROL_BITS(I2C_I2CON_STO_SI);
				I2Cdrv::devAddr_s = 0;
			}
			break;

		default: // Unknown status
			{
				I2C->u32I2CTOC = 0; // disable timeout counter
				_I2C_SET_CONTROL_BITS(I2C_I2CON_SI);
				I2Cdrv::devAddr_s = 0;
			}       
		}  
	}
}



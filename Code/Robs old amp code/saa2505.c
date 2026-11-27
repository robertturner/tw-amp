
#include "saa2505.h"
#include "rtos_twi_m.h"

/* PCM Mode registers */
// Patch Channels L/R to LS/RS (set to 1, default 0)
#define Host4stereo_H	0x40
#define Host4stereo_L	0x67

// Enable test I2S outputs (no volume control in this mode)
#define pcmtoallIIS_H	0x48
#define pcmtoallIIS_L	0x15


/* Status register defs */
#define General_H		0x80
#define General_L		0x00
enum {
	SOFT_RESET = 0,		// 1:Reset, 0: Operation
	SYSCLKEN,			// 1:Disable SYSCLK out, 0:enable
	SYSCLKDIV0,			// 00:1/4Clk, 01:1/2Clk, 10:Clk
	SYSCLKDIV1,
	INP_INT_DSP1,		// 1:Enable input DSP1 ints
	OUTP_INT_DSP1,		// 1:Enable output DSP1 ints
	INP_INT_DSP2,		// 1:Enable input DSP2 ints
	OUTP_INT_DSP2		// 1:Enable output DSP2 ints
};
enum {
	ACLKSEL = 0,		// 1:ACLK = 384fs, 0:ACLK = 256fs
	MEMCONFIG			// 1: Big-mem on DSP2, 0:swap mem
};

#define I2SControl_H	0x80
#define I2SControl_L	0x01
enum {
	IISMODE0 = 0,		// 00:I2S
	IISMODE1,
	IISINP,				// 1: EIAJ 16bit, 0: I2S
	IISI_SDB_EN,		// 1: SDBI aligned to WS (multi chan I2S), 0: SDBI is DSP1 input flag
	IISOUTMOD0 = 5,		// 00:I2S format, 01:EIAJ 16bit, 10:EIAJ 18bit, 11:EIAJ 20bit
	IISOUTMOD1,
	IISOUTMST			// 1:I2S outputs masters, 0:slaves
};
enum {
	IISOUTSPD = 0,		// 1:Outputs 0-2 double speed, 0:normal speed
	IIS3OUTSPD0,		// 00:Output 3 normal speed, 01:double speed, 10:quad speed
	IIS3OUTSPD1,
	IISO0EN,			// 1:SDO0 enabled
	IISO1EN,			// 1:SDO1 enabled
	IISO2EN,			// 1:SDO2 enabled
	IISO3EN,			// 1:SDO3 enabled
	IIS3CLKEN			// 1:outputs3 enabled
};

// Bit stream detection
#define HostPreambleC_H	0x1F
#define	HostPreambleC_L	0xDE
// No bitstream: $0AFFE
// AC3: $xxx10
// MPEG2: $xxx40 - $xxx90

#define PCMPreamblePc_H	0x5F
#define PCMPreamblePc_L	0xDE
// PCM samples: $0AFFE

static uint24_t rx;

void saa2505Init(void)
{
	// Reset, enable outputs, I2S to all outputs
	uint8_t a[] = { 0x80, 0x00, 0, 0, 0x5a, 0, 0x38, 0 };
	TwiTransfer(SAA2505_TWI_ADDRESS, a, 8, NULL, 0, twiNullCallback);
	a[0] = 0x48;
	a[1] = 0x15;
	a[2] = 0;
	a[3] = 0;
	a[4] = 1;
	TwiTransfer(SAA2505_TWI_ADDRESS, a, 5, NULL, 0, twiNullCallback);
}
void saa2505SoftReset(void)
{
	uint8_t a[] = { 0x80, 0x00, 0, 0, 1 };
	TwiTransfer(SAA2505_TWI_ADDRESS, a, 5, NULL, 0, NULL);
}

void saa2505Read(uint8_t high, uint8_t low, uint8_t *buff)
{
	uint8_t addr[] = { high, low };
	uart_putc(addr[0]);
	uart_putc(addr[1]);
	TwiTransfer(SAA2505_TWI_ADDRESS, addr, 2, buff, 3, NULL);
}

uint24_t saa2505HostPreamble(void)
{
	uint8_t addr[] = { HostPreambleC_H, HostPreambleC_L };
	TwiTransfer(SAA2505_TWI_ADDRESS, addr, 2, (uint8_t*)&rx, 3, NULL);
	return rx;
}

uint24_t saa2505PCMPreamble(void)
{
	uint8_t addr[] = { PCMPreamblePc_H, PCMPreamblePc_L };
	TwiTransfer(SAA2505_TWI_ADDRESS, addr, 2, (uint8_t*)&rx, 3, NULL);
	return rx;
}



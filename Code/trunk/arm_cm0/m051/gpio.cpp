

#include <gpio.h>


void EXTINT4()
{
	uint32_t u32P0Status, u32P1Status;
	
	// Keep and disable int flag
	u32P0Status = PORT0->ISRC;
    PORT0->ISRC = u32P0Status;

	u32P1Status = PORT1->ISRC;
    PORT1->ISRC = u32P1Status;

	// Right now we don't actually do anything with this
}

// GPIOP2P3P4_IRQHandler
void EXTINT5()
{
	uint32_t u32P2Status, u32P3Status, u32P4Status;
	
	// Keep and disable int flag
	u32P2Status = PORT2->ISRC;
    PORT2->ISRC = u32P2Status;

	u32P3Status = PORT3->ISRC;
    // Avoid to clear EINT0/1 INT flag
    u32P3Status = u32P3Status & ~(0x3 << 2); 
    PORT3->ISRC = u32P3Status;

	u32P4Status = PORT4->ISRC;
    PORT4->ISRC = u32P4Status;

	// Right now we don't actually do anything with this
}


void Gpio::configDir(GpioDir dir)
{
	unsigned shiftedBit = bit_m * bit_m;
	unsigned modeMask = shiftedBit | (shiftedBit << 1);

	unsigned modeBits = PORT_m->u32PMD;
	if (dir == Gpio::DirOutputQuasiIO)
		modeBits |= modeMask;
	else
	{
		modeBits &= ~modeMask;
		if (dir == Gpio::DirOutputFull)
			modeBits |= shiftedBit;
		else if (dir == Gpio::DirOutputOpenDrain)
			modeBits |= shiftedBit << 1;
	}
	PORT_m->u32PMD = modeBits;
}

void Gpio::disableInterrupt()
{
	bool isPort0or1 = (PORT_m == PORT0) || (PORT_m == PORT1);
	IRQn_Type irqn = isPort0or1 ? GPIO_P0P1_IRQn : GPIO_P2P3P4_IRQn;
	{
		// Clear the interrupt en bit, then check if any other GPIO interrupts are enabled
		PORT_m->IEN &= ~((bit_m << 16) | bit_m); // Both IR_EN and IF_EN

		if (isPort0or1)
		{
			if (PORT0->IEN || PORT1->IEN)
				return;
		}
		else
		{
			if (PORT2->IEN || PORT3->IEN || PORT4->IEN)
				return;
		}
		NVIC_DisableIRQ(irqn);
		return;
	}
}

void Gpio::enableInterruptOnFalling(bool enabled)
{
	bool isPort0or1 = (PORT_m == PORT0) || (PORT_m == PORT1);
	IRQn_Type irqn = isPort0or1 ? GPIO_P0P1_IRQn : GPIO_P2P3P4_IRQn;

	if (enabled)
	{
		PORT_m->IMD &= ~bit_m;
		PORT_m->IEN |= bit_m; // IF_EN(0:7)
		NVIC_SetPriority(irqn, (1<<__NVIC_PRIO_BITS) - 2);
		NVIC_EnableIRQ(irqn);
	}
	else
	{
		// Clear the interrupt en bit, then check if any other GPIO interrupts are enabled
		PORT_m->IEN &= ~((bit_m << 16) | bit_m); // Both IR_EN and IF_EN

		if (isPort0or1)
		{
			if (PORT0->IEN || PORT1->IEN)
				return;
		}
		else
		{
			if (PORT2->IEN || PORT3->IEN || PORT4->IEN)
				return;
		}
		NVIC_DisableIRQ(irqn);
	}
}

void Gpio::configInterrupt(GpioIntCtrl mode)
{
	bool isPort0or1 = (PORT_m == PORT0) || (PORT_m == PORT1);
	IRQn_Type irqn = isPort0or1 ? GPIO_P0P1_IRQn : GPIO_P2P3P4_IRQn;
	if (mode == Gpio::InterruptDisable)
	{
		// Clear the interrupt en bit, then check if any other GPIO interrupts are enabled
		PORT_m->IEN &= ~((bit_m << 16) | bit_m); // Both IR_EN and IF_EN

		if (isPort0or1)
		{
			if (PORT0->IEN || PORT1->IEN)
				return;
		}
		else
		{
			if (PORT2->IEN || PORT3->IEN || PORT4->IEN)
				return;
		}
		NVIC_DisableIRQ(irqn);
		return;
	}

	if (mode == Gpio::InterruptOnRising || 
		mode == Gpio::InterruptOnFalling ||
		mode == Gpio::InterruptOnRisingOrFalling)
	{
		// Edge triggered
		PORT_m->IMD &= ~bit_m;
	}
	else
	{
		// Level triggered
		PORT_m->IMD |= bit_m;
	}

	if (mode == Gpio::InterruptOnRising || 
		mode == Gpio::InterruptOnRisingOrFalling ||
		mode == Gpio::InterruptOnHigh ||
		mode == Gpio::InterruptOnHighOrLow)
	{
		PORT_m->IEN |= (bit_m << 16); // IR_EN(16:23)
	}
	if (mode == Gpio::InterruptOnFalling ||
		mode == Gpio::InterruptOnRisingOrFalling ||
		mode == Gpio::InterruptOnLow ||
		mode == Gpio::InterruptOnHighOrLow)
	{
		PORT_m->IEN |= bit_m; // IF_EN(0:7)
	}

	NVIC_SetPriority(irqn, (1<<__NVIC_PRIO_BITS) - 2);
	NVIC_EnableIRQ(irqn);
}


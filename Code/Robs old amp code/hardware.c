

#include "hardware.h"

void HardwareInit(void)
{
	DDRA = _BV(0) | _BV(1) | _BV(3) | _BV(4) | _BV(5); // CS8416 reset
	DDRB = _BV(5) | _BV(7) | _BV(TAS5152_SD_PIN) | _BV(TAS5152_OTW_PIN);
	//DDRC = _BV(LCD_LEFT_CS) | _BV(LCD_A0) | _BV(4); // fan pin 4
	DDRC = _BV(LCD_LEFT_CS) | _BV(LCD_A0);
	DDRD = _BV(FAN_PIN);
	//PORTB = _BV(TAS5152_SD_PIN) | _BV(TAS5152_OTW_PIN);
	PORTB = 0;
	PORTD = _BV(3) | _BV(4); // Rotary encoder pullups
	PSU_OFF();
	CS8416_RESET();
	TAS5518_RESET();
	SAA2505_RESET();
	SAA2505_MODE_PCM();
	
}



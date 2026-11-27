

#ifndef _H_HARDWARE
#define _H_HARDWARE

#include <avr/io.h>

//****** AMP ******

#define CS8416_RESET()		PORTA &= ~_BV(1)
#define CS8416_ENABLE()		PORTA |= _BV(1)
#define CS8416_TWI_ADDRESS	(0x2A)

#define TAS5518_RESET()		PORTA &= ~_BV(0)
#define TAS5518_ENABLE()	PORTA |= _BV(0)
#define TAS5518_TWI_ADDRESS	(0x36)

#define SAA2505_RESET()		PORTA |= _BV(3)
#define SAA2505_ENABLE()	PORTA &= ~_BV(3)
#define SAA2505_MODE_PCM()	PORTA |= _BV(4); \
							PORTA &= ~_BV(5)
#define SAA2505_MODE_AC3()	PORTA &= ~_BV(4); \
							PORTA |= _BV(5)
#define SAA2505_MODE_MPEG()	PORTA |= _BV(4) | _BV(5)
#define SAA2505_TWI_ADDRESS	(0x58 << 1)

#define TAS5152_SD_PIN		(2)
#define TAS5152_SD_PORT		PORTB
#define TAS5152_SD_DDR		DDRB
#define TAS5152_OTW_PIN		(4)
#define TAS5152_OTW_PORT	PORTB
#define TAS5152_OTW_DDR		DDRB

#define GPIO_TWI_ADDRESS	(0x44 << 1)

#define PSU_PIN				(6)
#define PSU_OFF()			DDRA &= ~_BV(PSU_PIN)
#define PSU_ON()			DDRA |= _BV(PSU_PIN)
#define PSU_ON_DELAY		(400)

#define FAN_PORT			PORTD
#define FAN_PIN				(5)

#define LCD_LEFT_CS			(2)
#define LCD_A0				(7)
#define CS_LEFT_ENABLE()	PORTC &= ~_BV(LCD_LEFT_CS)
#define CS_LEFT_DISABLE()	PORTC |= _BV(LCD_LEFT_CS)

#define MODE_CMD()			PORTC &= ~_BV(LCD_A0)
#define MODE_DATA()			PORTC |= _BV(LCD_A0)


void HardwareInit(void);

#endif /* _H_HARDWARE */

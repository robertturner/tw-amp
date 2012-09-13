
#ifndef _H_HARDWARE
#define _H_HARDWARE

#ifndef _BV
#define _BV(bit) (1 << (bit))
#endif


#define PSU_CTRL_PORT	1
#define PSU_CTRL_PIN	1
#define AMP_RESET_PORT	0
#define AMP_RESET_PIN	0
#define AN_PDN_PORT		0
#define AN_PDN_PIN		5
#define AMP_PDN_PORT	0
#define AMP_PDN_PIN		3

#define CLIP_PORT		0
#define CLIP_PIN		1
#define OTW_PORT		0
#define OTW_PIN			2
#define FAULT_PORT		0
#define FAULT_PIN		7


#define PBTL_PORT		0
#define PBTL_PIN		4
#define IN_SEL_PORT		0
#define IN_SEL_PIN		6

#define PSU_FB_PORT		1
#define PSU_FB_PIN		0

#define IO1_PORT		1
#define IO1_PIN			7
#define IO2_PORT		1
#define IO2_PIN			4
#define IO3_PORT		1
#define IO3_PIN			6
#define IO4_PORT		1
#define IO4_PIN			2


#define I2C_ADDR_TAS5508	0x36
#define I2C_ADDR_CS8416		0x2A

#define TICKS_PER_MS		1
#define MS_TO_TICKS(_ms)	((_ms) / TICKS_PER_MS)

#endif // _H_HARDWARE

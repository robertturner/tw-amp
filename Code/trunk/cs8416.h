
#ifndef _H_CS8416
#define _H_CS8416

#include <stdint.h>
#include <i2c.h>
#include <hardware.h>

class Cs8416
{
public:
	static I2Cdrv::Status SetInput(unsigned input);
	static I2Cdrv::Status Disable();

	// Read the Format Detect Status register (0x0B)
	static I2Cdrv::Status ReadFormat(uint8_t &fmt);
	// Format byte decodes: a decoded stream of any kind / non-silent PCM
	static inline bool IsStream(uint8_t fmt) { return (fmt & 0x78) != 0; }	// PCM | IEC61937 | DTS_LD | DTS_CD
	static inline bool IsMusic(uint8_t fmt) { return (fmt & 0x40) && !(fmt & 0x02); }	// PCM && !DGTL_SIL
};

#endif // _H_CS8416


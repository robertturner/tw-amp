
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
};

#endif // _H_CS8416


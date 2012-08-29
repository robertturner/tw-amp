
#ifndef _H_M051_ADC
#define _H_M051_ADC

#include <cmsis.h>
#include <force_inline.h>



class Adc
{
public:

	typedef enum
	{
        Ch0 = 0,
        Ch1,
        Ch2,
        Ch3,
        Ch4,
        Ch5,
        Ch6,
        Ch7,
        ChBandgap = 8,
	} channels_t;

	static void initialise();
	static void close();

	static int readChannel(channels_t channel);
};

#endif // _H_M051_ADC

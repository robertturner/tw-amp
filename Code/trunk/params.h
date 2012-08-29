

#ifndef _H_PARAMS
#define _H_PARAMS

#include "paramManager.h"
#include "../avr/main/fixedpoint.h"

enum dataTypes
{
	q0 = 0,
	q12 = 12,
	q14 = 14,
	q15 = 15,
};


enum parameters
{
	BAT_V_FILTER_A0,
	BAT_V_NUM_PER_CHECK,
	BAT_V_REF_OFFSET,
	BAT_V_REF_GAIN,
	BAT_BAL_AUTO,
	SYS_COMMS_TIMEOUT,
	BAT_BAL_INVERT,
};

static const int32_t paramDefaults[] = 
{
	FtoQ(.125F, int32_t, 15).RawVal,	// BAT_V_FILTER_A0
	4,									// BAT_V_NUM_PER_CHECK
	FtoQ(0.0F, int32_t, 0).RawVal,		// BAT_V_REF_OFFSET
	FtoQ(1.0F, int32_t, 14).RawVal,		// BAT_V_REF_GAIN
	0,									// BAT_BAL_AUTO
	10,									// SYS_COMMS_TIMEOUT
	1,									// BAT_BAL_INVERT
};

static const dataTypes paramTypes[sizeof(paramDefaults) / sizeof(int32_t)] = 
{
	q15,	// BAT_V_FILTER_A0
	q0,		// BAT_V_NUM_PER_CHECK
	q0,		// BAT_V_REF_OFFSET
	q14,	// BAT_V_REF_GAIN
	q0,		// BAT_BAL_AUTO
	q0,		// SYS_COMMS_TIMEOUT
	q0,		// BAT_BAL_INVERT
};


extern void batMonParamChanged(unsigned index, int32_t val);


static const ParamManager::paramChangedHandler paramChangedHandlers[sizeof(paramDefaults) / sizeof(int32_t)] = 
{
	batMonParamChanged,		// BAT_V_FILTER_A0
	0,						// BAT_V_NUM_PER_CHECK
	0,						// BAT_V_REF_OFFSET
	0,						// BAT_V_REF_GAIN
	batMonParamChanged,		// BAT_BAL_AUTO
	0,						// SYS_COMMS_TIMEOUT
	0,						// BAT_BAL_INVERT
};

#endif // _H_PARAMS



#ifndef _H_PARAMS
#define _H_PARAMS

#include "paramManager.h"
#include "fixedpoint.h"

enum dataTypes
{
	q0 = 0,
	q12 = 12,
	q14 = 14,
	q15 = 15,
};


enum parameters
{
	TEST_PARAM
};

static const int32_t paramDefaults[] = 
{
	FtoQ(.125F, int32_t, 15).RawVal,	// TEST_PARAM
};

static const dataTypes paramTypes[sizeof(paramDefaults) / sizeof(int32_t)] = 
{
	q15,	// TEST_PARAM
};


extern void batMonParamChanged(unsigned index, int32_t val);


static const ParamManager::paramChangedHandler paramChangedHandlers[sizeof(paramDefaults) / sizeof(int32_t)] = 
{
//	batMonParamChanged,		// TEST_PARAM
	0,						// TEST_PARAM
};

#endif // _H_PARAMS

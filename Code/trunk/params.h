

#ifndef _H_PARAMS
#define _H_PARAMS

#include "paramManager.h"
#include "fixedpoint.h"

enum dataTypes
{
	q0 = 0,
	q2 = 2,
	q12 = 12,
	q14 = 14,
	q15 = 15,
};


enum parameters
{
	INPUT_SRC = 0,
	VOLUME_DB,
	AMP_BASS,
	AMP_TREBLE,
};

static const int32_t paramDefaults[] = 
{
	0,									// INPUT_SRC
	0x3FF,								// VOLUME_DB
	0,									// AMP_BASS
	0,									// AMP_TREBLE
};

static const dataTypes paramTypes[sizeof(paramDefaults) / sizeof(int32_t)] = 
{
	q0,		// INPUT_SRC
	q0,		// VOLUME_DB
	q0,		// AMP_BASS
	q0,		// AMP_TREBLE
};


extern "C" void ampCtrlParamUpdater(unsigned index, int32_t &val);

static const ParamManager::paramChangedHandler paramChangedHandlers[sizeof(paramDefaults) / sizeof(int32_t)] = 
{
	ampCtrlParamUpdater,		// INPUT_SRC
	ampCtrlParamUpdater,		// VOLUME_DB
	ampCtrlParamUpdater,		// AMP_BASS
	ampCtrlParamUpdater,		// AMP_TREBLE
};

#endif // _H_PARAMS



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
	UI_TONE_TIMEOUT_MS,
	DEBOUNCE_MS,
	VOL_DB_STEP,
	VOL_STEP_OFFSET
};

static const int32_t paramDefaults[] = 
{
	0,									// INPUT_SRC
	0x3FF,								// VOLUME_DB
	0,									// AMP_BASS
	0,									// AMP_TREBLE
	5000,								// UI_TONE_TIMEOUT_MS
	4,									// DEBOUNCE_MS
	FtoQ(2.0F, int32_t, 2).RawVal,		// VOL_DB_STEP
	2,									// VOL_STEP_OFFSET
};

static const dataTypes paramTypes[sizeof(paramDefaults) / sizeof(int32_t)] = 
{
	q0,		// INPUT_SRC
	q2,		// VOLUME_DB
	q0,		// AMP_BASS
	q0,		// AMP_TREBLE
	q0,		// UI_TONE_TIMEOUT_MS
	q0,		// DEBOUNCE_MS
	q2,		// VOL_DB_STEP
	q0,		// VOL_STEP_OFFSET
};


extern "C" void ampCtrlParamUpdater(unsigned index, int32_t &val);
extern "C" void uiCtrlParamUpdater(unsigned index, int32_t &val);

static const ParamManager::paramChangedHandler paramChangedHandlers[sizeof(paramDefaults) / sizeof(int32_t)] = 
{
	ampCtrlParamUpdater,		// INPUT_SRC
	ampCtrlParamUpdater,		// VOLUME_DB
	ampCtrlParamUpdater,		// AMP_BASS
	ampCtrlParamUpdater,		// AMP_TREBLE
	0,							// UI_TONE_TIMEOUT_MS
	0,							// DEBOUNCE_MS
	uiCtrlParamUpdater,			// VOL_DB_STEP
	uiCtrlParamUpdater,			// VOL_STEP_OFFSET
};

#endif // _H_PARAMS

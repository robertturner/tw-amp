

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
	VOL_STEP_OFFSET,
	AUTOMUTE_SPDIF_INPUT,
	AUTOMUTE_ANALOG_INPUT,
	NUM_PARAMS
};

static const int32_t paramDefaults[] = 
{
	0,									// INPUT_SRC
	-80,								// VOLUME_DB: -20 dB (1/4 dB units). Bug B1: was 0x3FF, a register value, which clamped to +17.75 dB
	0,									// AMP_BASS
	0,									// AMP_TREBLE
	5000,								// UI_TONE_TIMEOUT_MS
	4,									// DEBOUNCE_MS
	FtoQ(2.0F, int32_t, 2).RawVal,		// VOL_DB_STEP
	2,									// VOL_STEP_OFFSET
	0x0F,								// AUTOMUTE_SPDIF_INPUT Tas5508::AutomuteDelay110ms | Tas5508::AutomuteThreshBit1
	0xDF,								// AUTOMUTE_ANALOG_INPUT Tas5508::AutomuteDelay110ms | Tas5508::AutomuteThreshBit13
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
	q0,		// AUTOMUTE_SPDIF_INPUT
	q0,		// AUTOMUTE_ANALOG_INPUT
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
	ampCtrlParamUpdater,		// AUTOMUTE_SPDIF_INPUT
	ampCtrlParamUpdater,		// AUTOMUTE_ANALOG_INPUT
};

#endif // _H_PARAMS

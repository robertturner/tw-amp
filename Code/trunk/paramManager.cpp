
#include "paramManager.h"

const int32_t * ParamManager::defaults_m = 0;
const ParamManager::paramChangedHandler * ParamManager::changedHandlers_m = 0;

static uint32_t calcCrc(unsigned num)
{
	uint32_t crc = FirmwareManager::crc32init;
	FirmwareManager::crc32(crc, (uint8_t*)ParamManager::ParamsStartLoc, num * 4);
	FirmwareManager::crc32(crc, (uint8_t*)ParamManager::ParamsNumLoc, 4);
	return crc;
}

static void progVals(unsigned numParams, const int32_t *vals)
{
	M051Ctrl::regUnlock();
	FirmwareManager::enableISP(true);

	// Erase, write defaults, write num and then crc
	// EACH PARAM IS 4 BYTES!

	FirmwareManager::erasePage(ParamManager::ParamsPageLoc);

	uint32_t crc = FirmwareManager::crc32init;
	for (unsigned i = 0; i < numParams; ++i)
	{
		int32_t val = vals[i];
		FirmwareManager::writeWord(ParamManager::ParamsStartLoc + (i * 4), val);
		FirmwareManager::crc32(crc, (uint8_t*)&val, 4);
	}

	FirmwareManager::writeWord(ParamManager::ParamsNumLoc, numParams);
	FirmwareManager::crc32(crc, (uint8_t*)&numParams, 4);
	FirmwareManager::writeWord(ParamManager::ParamsCrcLoc, crc);

	FirmwareManager::enableISP(false);
	M051Ctrl::regLock();
}

bool ParamManager::getParam32(unsigned index, int32_t &val)
{
	if (!defaults_m || index >= getExpectedNum())
		return false;
	val = readRaw(index);
	return true;
}

bool ParamManager::setParam32(unsigned index, int32_t val)
{
	unsigned numParams = getExpectedNum();
	if (!defaults_m || index > numParams)
		return false;

	if (changedHandlers_m != 0 && changedHandlers_m[index] != 0)
		changedHandlers_m[index](index, val);

	int32_t paramBackup[numParams];
	for (unsigned i = 0; i < numParams; ++i)
		paramBackup[i] = readRaw(i);
	paramBackup[index] = val;

	progVals(numParams, paramBackup);
#if 0
	if ((numParamsExpected > MaxNumParams) || // corrupted num
		(crcExpected != calcCrc(numParamsExpected))
	{
		progVals(numParams, defaults);
	}
#endif

	return true;
}

bool ParamManager::poke(unsigned index)
{
	unsigned numParams = getExpectedNum();
	if (!defaults_m || index >= numParams)
		return false;
	int32_t val = readRaw(index), prevVal = val;
	if (changedHandlers_m != 0 && changedHandlers_m[index] != 0)
	{
		changedHandlers_m[index](index, val);
		if (prevVal != val) // Was val changed?
		{
			int32_t paramBackup[numParams];
			for (unsigned i = 0; i < numParams; ++i)
				paramBackup[i] = readRaw(i);
			paramBackup[index] = val;

			progVals(numParams, paramBackup);
		}
	}
	return true;
}

bool ParamManager::isDefault(unsigned index, bool &val)
{
	if (!defaults_m || index >= getExpectedNum())
		return false;
	val = defaults_m[index] == readRaw(index);
	return true;
}

bool ParamManager::loadDefault(unsigned index)
{
	if (!defaults_m || index >= getExpectedNum())
		return false;
	return setParam32(index, defaults_m[index]);
}

uint32_t ParamManager::getExpectedNum()
{
	if (!defaults_m)
		return 0;
	uint32_t expected = *((volatile uint32_t*)ParamsNumLoc);
	return (expected > MaxNumParams) ? 0 : expected;
}

void ParamManager::initialise(unsigned numParams, const int32_t defaults[], const paramChangedHandler changedHandlers[])
{
	// Read all params and check crc
	// Remember crc and size can be unitialised also (0xFFFFFFFF)

	changedHandlers_m = changedHandlers;
	defaults_m = defaults;
	if (numParams > MaxNumParams)
		numParams = MaxNumParams;

	uint32_t numParamsExpected = *((volatile uint32_t*)ParamsNumLoc); // Don't use getExpectedNum as it may return zero
	uint32_t crcExpected = getExpectedCrc();

	// Want to allow num params to grow without destroying existing ones
	// progVals if expected num and crc are bad, otherwise fill missing ones in with defaults.
	// There is corner case where numParamsExpected is greater than numParams: remove top ones as can't guarantee compatibility

	if ((numParamsExpected > MaxNumParams) || // corrupted num
		(crcExpected != calcCrc(numParamsExpected)))
	{
		progVals(numParams, defaults);
	}
	else if (numParamsExpected != numParams) // more or less
	{
		int32_t paramBackup[numParams];
		unsigned i;
		for (i = 0; i < numParamsExpected; ++i)
			paramBackup[i] = readRaw(i);
		// Fill rest in with defaults
		for (; i < numParams; ++i)
			paramBackup[i] = defaults[i];
		progVals(numParams, paramBackup);
	}
	else
	{
		// All good
	}
#if 0
	if ((numParamsExpected != numParams) ||
		(crcExpected != calcCrc(numParams)))
	{
		// load + store defaults

		progVals(numParams, defaults);
	}
#endif
}


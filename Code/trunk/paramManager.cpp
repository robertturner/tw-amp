
#include "paramManager.h"
#include "critical.h"

const int32_t * ParamManager::defaults_m = 0;
const ParamManager::paramChangedHandler * ParamManager::changedHandlers_m = 0;
unsigned ParamManager::num_m = 0;
int32_t ParamManager::ram_m[ParamManager::MaxRamParams];
volatile unsigned ParamManager::saveCountdown_m = 0;

static uint32_t calcCrc(unsigned num)
{
	uint32_t crc = FirmwareManager::crc32init;
	FirmwareManager::crc32(crc, (uint8_t*)ParamManager::ParamsStartLoc, num * 4);
	FirmwareManager::crc32(crc, (uint8_t*)ParamManager::ParamsNumLoc, 4);
	return crc;
}

// Erase the param page and write vals, count and CRC.
// Runs with interrupts disabled: command handlers (0x29/0x2A/0x2B) also drive the
// flash controller and lock/unlock protected registers, and must not interleave.
// The CPU stalls during the page erase anyway, so this costs no extra latency.
static void progVals(unsigned numParams, const int32_t *vals)
{
	uint32_t primask = irqSave();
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
	irqRestore(primask);
}

void ParamManager::scheduleSave(SaveMode mode)
{
	uint32_t primask = irqSave();
	if (mode == SaveNow || saveCountdown_m == 1)
		saveCountdown_m = 1;
	else
		saveCountdown_m = DeferredSaveMs; // restart the idle timer
	irqRestore(primask);
}

void ParamManager::Service()
{
	int32_t snapshot[MaxRamParams];
	unsigned n;

	uint32_t primask = irqSave();
	if (saveCountdown_m == 0 || --saveCountdown_m != 0)
	{
		irqRestore(primask);
		return;
	}
	n = num_m;
	for (unsigned i = 0; i < n; ++i)
		snapshot[i] = ram_m[i];
	irqRestore(primask);

	progVals(n, snapshot);
}

bool ParamManager::getParam32(unsigned index, int32_t &val)
{
	if (!defaults_m || index >= num_m)
		return false;
	val = ram_m[index];
	return true;
}

bool ParamManager::setParam32(unsigned index, int32_t val, SaveMode mode)
{
	// Bug B4: this used to be "index > numParams", which let index == numParams call a
	// handler past the end of the table and write past the end of a stack array.
	if (!defaults_m || index >= num_m)
		return false;

	if (changedHandlers_m != 0 && changedHandlers_m[index] != 0)
		changedHandlers_m[index](index, val); // may clamp val

	uint32_t primask = irqSave();
	bool changed = ram_m[index] != val;
	ram_m[index] = val;
	bool flush = (mode == SaveNow) && (saveCountdown_m != 0);
	irqRestore(primask);

	// Bug B3: only write flash when something changed (an explicit SaveNow also
	// flushes any deferred save that is still waiting).
	if (changed || flush)
		scheduleSave(mode);
	return true;
}

bool ParamManager::poke(unsigned index)
{
	if (!defaults_m || index >= num_m)
		return false;
	int32_t val = ram_m[index], prevVal = val;
	if (changedHandlers_m != 0 && changedHandlers_m[index] != 0)
	{
		changedHandlers_m[index](index, val);
		if (prevVal != val) // Was val changed (clamped)?
		{
			ram_m[index] = val;
			scheduleSave(SaveNow);
		}
	}
	return true;
}

bool ParamManager::isDefault(unsigned index, bool &val)
{
	if (!defaults_m || index >= num_m)
		return false;
	val = defaults_m[index] == ram_m[index];
	return true;
}

bool ParamManager::loadDefault(unsigned index)
{
	if (!defaults_m || index >= num_m)
		return false;
	return setParam32(index, defaults_m[index]);
}

uint32_t ParamManager::getExpectedNum()
{
	return defaults_m ? num_m : 0;
}

void ParamManager::initialise(unsigned numParams, const int32_t defaults[], const paramChangedHandler changedHandlers[])
{
	// Read all params and check crc
	// Remember crc and size can be unitialised also (0xFFFFFFFF)
	// Runs from main() before interrupts are enabled, so it may write flash directly.

	if (numParams > MaxNumParams)
		numParams = MaxNumParams;
	if (numParams > MaxRamParams)
		numParams = MaxRamParams;

	uint32_t numParamsExpected = *((volatile uint32_t*)ParamsNumLoc); // count stored in flash
	uint32_t crcExpected = getExpectedCrc();

	// Want to allow num params to grow without destroying existing ones
	// progVals if expected num and crc are bad, otherwise fill missing ones in with defaults.
	// If flash holds more params than this firmware knows, the extra ones are dropped.

	if ((numParamsExpected > MaxNumParams) || // corrupted num
		(crcExpected != calcCrc(numParamsExpected)))
	{
		progVals(numParams, defaults);
	}
	else if (numParamsExpected != numParams) // more or less
	{
		int32_t paramBackup[MaxRamParams];
		unsigned keep = (numParamsExpected < numParams) ? numParamsExpected : numParams;
		unsigned i;
		for (i = 0; i < keep; ++i)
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

	for (unsigned i = 0; i < numParams; ++i)
		ram_m[i] = readRaw(i);
	num_m = numParams;
	changedHandlers_m = changedHandlers;
	defaults_m = defaults;
}


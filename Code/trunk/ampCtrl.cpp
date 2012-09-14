
/* Main amp state machine
 */

#include "ampCtrl.h"
#include <i2c.h>
#include "params.h"

#include "tas5508.h"
#include "cs8416.h"



void ampCtrlParamUpdater(unsigned index, int32_t &val)
{
	if (ampCtrl.CurrentState() == AmpStates::Run)
	{
		if (index == INPUT_SRC)
		{
			if (val > InputSrcAnalog || val < 0)
				val = (val < 0) ? 0 : InputSrcAnalog;
			bool analog = val == InputSrcAnalog;
			inSel = (analog ? 1 : 0);
			if (analog)
			{
				// Init analog
				AN_PDN_OFF();
				if (Cs8416::Disable() != I2Cdrv::NotRunning)
					ampCtrl.SetErr(AmpCtrl::ErrorComm);
			}
			else
			{
				AN_PDN_ON();
				if (Cs8416::SetInput((unsigned)val) != I2Cdrv::NotRunning)
					ampCtrl.SetErr(AmpCtrl::ErrorComm);
			}
		}
		if (index == VOLUME_DB)
		{
			int32_t upperLim = 0x3FF, lowerLim = 0x1;
			if (val > upperLim || val < lowerLim)
				val = (val < lowerLim) ? lowerLim : upperLim;
			if (Tas5508::SetVol(val) != I2Cdrv::NotRunning)
				ampCtrl.SetErr(AmpCtrl::ErrorComm);
		}
		if (index == AMP_BASS ||
			index == AMP_TREBLE)
		{
			int32_t upperLim = 18, lowerLim = -18;
			if (val > upperLim || val < lowerLim)
				val = (val < lowerLim) ? lowerLim : upperLim;
			if (Tas5508::SetTone(val, index == AMP_BASS) != I2Cdrv::NotRunning)
				ampCtrl.SetErr(AmpCtrl::ErrorComm);
		}
	}
}

void AmpCtrl::Action(AmpStates::States state, bool entering)
{
	switch (state)
	{
	case AmpStates::Init:
		if (!entering)
		{
			if (TimerUp())
			{
				NewState(AmpStates::Start);
			}			
			else if (!TimerRunning())
			{
				AMP_RESET_ON();
				inSel = 1; // unloads the CS8416 SDATA
				pbtl = 0;
				StartTimer(MS_TO_TICKS(50));
			}
		}
		break;
	case AmpStates::Start:
		if (entering)
		{
			AMP_RESET_OFF(); // Come out of reset
			AMP_PDN_ON(); // Vol set to 0
			AN_PDN_ON();
			StartTimer(MS_TO_TICKS(200));
		}
		else
		{
			if (TimerUp())
			{
				AMP_PDN_OFF();
				NewState(AmpStates::Run);
				if (Tas5508::Init() != I2Cdrv::NotRunning)
					NewState(AmpStates::CommError);
			}
			else
			{
				// wait
			}
		}
		break;
	case AmpStates::Run:
		if (entering)
		{
			bool ok = ParamManager::poke(INPUT_SRC);
			ok &= ParamManager::poke(VOLUME_DB);
			ok &= ParamManager::poke(AMP_BASS);
			ok &= ParamManager::poke(AMP_TREBLE);
			if (!ok)
				NewState(AmpStates::SoftError);
		}
		else
		{
			if (err_m != ErrorNone)
			{
				if (err_m == ErrorSoft)
					NewState(AmpStates::SoftError);
				else
					NewState(AmpStates::CommError);
			}
			else
			{
			}

		}
		break;
	case AmpStates::CommError:
		if (entering)
		{
			err_m = ErrorNone;
			if (commsErrCnt_m < INT32_MAX)
				++commsErrCnt_m;
		}
		else
		{
			I2Cdrv::ClearStatus();
			NewState(AmpStates::Init);
		}
		break;
	case AmpStates::SoftError:
		if (entering)
		{
			err_m = ErrorNone;
			if (softErrCnt_m < INT32_MAX)
				++softErrCnt_m;
		}
		else
		{
			// Do anything here?
			NewState(AmpStates::Init);
		}
		break;
	default:
		break;
	}
}

AmpCtrl ampCtrl(AmpStates::Init);




#include "uiCtrl.h"
#include "params.h"
#include <gpio.h>
#include "encoder.h"
#include "hardware.h"

extern Gpio uiIo1, uiIo2, uiIo3, uiIo4;

QuadEnc enc;

static int volDBs[15];

void UICtrl::CheckIO()
{
	static int32_t encDebounce = 0, buttonDebounce = 0;
	static bool prevButtonState = false;

	if (encDebounce)
		--encDebounce;
	else 
	{
		QuadEnc::Transitions t = enc.Check(!!uiIo1.read(), !!uiIo2.read());
		if (t != QuadEnc::EncNone)
		{
			Event((t == QuadEnc::EncFwd) ? UIEvents::EncFwd : UIEvents::EncBack);
			ParamManager::getParam(DEBOUNCE_MS, encDebounce);
			encDebounce = MS_TO_TICKS(encDebounce);
		}
	}

	if (buttonDebounce)
	{
		--buttonDebounce;
	}
	else 
	{
		bool button = !!uiIo3.read();
		if (prevButtonState != button)
		{
			prevButtonState = button;
			ParamManager::getParam(DEBOUNCE_MS, buttonDebounce);
			buttonDebounce = MS_TO_TICKS(buttonDebounce); // was assigned to encDebounce (typo)
			if (button)
				Event(UIEvents::ButtonPress);
		}
	}
}

void UICtrl::Action(UIStates::States state, bool entering)
{

	switch (state)
	{
	case UIStates::Init:
		uiIo1.configDir(Gpio::DirInputTristate);
		uiIo2.configDir(Gpio::DirInputTristate);
		uiIo3.configDir(Gpio::DirInputTristate);
		uiIo4.configDir(Gpio::DirInputTristate);

		// Calculate DB steps
		ParamManager::poke(VOL_DB_STEP);

		NewState(UIStates::Normal);
		break;
	case UIStates::Normal:
		if (entering)
		{
			Event(UIEvents::VolUpdate);
		}
		else
		{
			CheckIO();

			if (EventsPending(UIEvents::VolUpdate | UIEvents::EncFwd | UIEvents::EncBack))
			{
				int32_t vol;
				ParamManager::getParam(VOLUME_DB, vol);
				if (RunPending(UIEvents::VolUpdate))
				{
					// Update LEDs
				}
				bool tmp;
				if ((tmp = RunPending(UIEvents::EncFwd)) || RunPending(UIEvents::EncBack))
				{
					// Update param (event gets called once updated)
					int idx;
					for (idx = 0; idx < ((int)(sizeof(volDBs)/sizeof(*volDBs)) - 1); ++idx)
					{
						if (vol >= volDBs[idx] && vol < volDBs[idx + 1])
							break;
					}
					idx += tmp ? 1 : -1;
					//idx = (idx < 0) ? 0 : ((idx >= sizeof(volDBs)/sizeof(*volDBs)) ? (sizeof(volDBs)/sizeof(*volDBs) - 1) : idx);
					if (idx < 0)
						idx = 0;
					else if (idx >= (int)(sizeof(volDBs)/sizeof(*volDBs)))
						idx = sizeof(volDBs)/sizeof(*volDBs) - 1;
					vol = volDBs[idx];
					ParamManager::setParam(VOLUME_DB, vol, ParamManager::SaveDeferred); // B3: no flash write per encoder step
				}
			}			
			else if (RunPending(UIEvents::ButtonPress) || RunPending(UIEvents::BassUpdate))
				NewState(UIStates::BassUpdate);
			else if (RunPending(UIEvents::TrebleUpdate))
				NewState(UIStates::TrebleUpdate);
		}
		break;
	case UIStates::BassUpdate:
	case UIStates::TrebleUpdate:
		if (entering)
		{
			// Force an event update
			Event((state == UIStates::BassUpdate) ? UIEvents::BassUpdate : UIEvents::TrebleUpdate);
		}
		else
		{
			CheckIO();

			if (RunPending(UIEvents::ButtonPress))
			{
				if (state == UIStates::BassUpdate)
					NewState(UIStates::TrebleUpdate);
				else
					NewState(UIStates::Normal);
			}
			else if (EventsPending(UIEvents::BassUpdate | UIEvents::TrebleUpdate | UIEvents::EncFwd | UIEvents::EncBack))
			{
				int param = (state == UIStates::BassUpdate) ? AMP_BASS : AMP_TREBLE;
				int32_t val;
				ParamManager::getParam(param, val);

				bool tmp = false;
				if (RunPending(UIEvents::BassUpdate))
				{
					if (state == UIStates::BassUpdate)
						tmp = true;
					else
						NewState(UIStates::TrebleUpdate);
				}
				else if (RunPending(UIEvents::TrebleUpdate))
				{
					if (state == UIStates::TrebleUpdate)
						tmp = true;
					else
						NewState(UIStates::BassUpdate);
				}
				if (tmp)
				{
					int32_t timeout;
					ParamManager::getParam(UI_TONE_TIMEOUT_MS, timeout);
					StartTimer(MS_TO_TICKS(timeout));
					
					// Update LEDs

				}
				if ((tmp = RunPending(UIEvents::EncFwd)) || RunPending(UIEvents::EncBack))
				{
					// Update param (event gets called once updated)
					val += tmp ? 1 : -1;
					ParamManager::setParam(param, val, ParamManager::SaveDeferred); // will cause an event update (reseting the timer)
				}
			}
			else if (TimerUp() || RunPending(UIEvents::VolUpdate))
			{
				NewState(UIStates::Normal);
			}
		}
		break;
	case UIStates::SoftError:
		break;
	default:
		NewState(UIStates::SoftError);
	}
}


void uiCtrlParamUpdater(unsigned index, int32_t &val)
{
	if (index == VOL_DB_STEP ||
		index == VOL_STEP_OFFSET)
	{
		int32_t steps, offset;
		if (index == VOL_DB_STEP)
		{
			if (val < FtoQ(0.25F, int32_t, 2).RawVal)
				val = FtoQ(0.25F, int32_t, 2).RawVal;
			steps = val;
			ParamManager::getParam(VOL_STEP_OFFSET, offset);
		}
		else
		{
			if (val < 0)
				val = 0;
			offset = val;
			ParamManager::getParam(VOL_DB_STEP, steps);
		}

		volDBs[0] = -951; // lowest step is mute
		for (unsigned i = 1; i < sizeof(volDBs)/sizeof(*volDBs); i++)
		{
			volDBs[i] = (i - ((sizeof(volDBs)/sizeof(*volDBs) - 1) - offset)) * steps;
		}
	}
}

UICtrl uiCtrl;


#ifndef _H_STATE_MACH
#define _H_STATE_MACH

#include <stdint.h>
#include "force_inline.h"

template<typename T>
class FSM
{
public:

	FSM(T firstState)
		: currentState_m(firstState), delay_m(-1)
	{ 
		//Action(currentState_m, true); // <-- Can't call virtual method in constructor blah blah
	}

	inline void Do()
	{
		if (delay_m > 0)
		{
			--delay_m;
		}
		Action(currentState_m, false);
	}

	inline T CurrentState() { return currentState_m; }

	inline int GetDelay() { return delay_m; }

protected:
	virtual void Action(T state, bool entering) = 0;

	void NewState(T newState)
	{
		TimerReset();
		currentState_m = newState;
		Action(currentState_m, true);
	}

	inline void StartTimer(unsigned numTicks)
	{
		if (numTicks > INT32_MAX)
			numTicks = INT32_MAX;
		delay_m = (int)numTicks;
	}
	inline bool TimerUp() { return delay_m == 0; }
	inline bool TimerRunning() { return delay_m > 0; }
	inline void TimerReset() { delay_m = -1; }

private:
	T currentState_m;
	int delay_m;
};




#endif // _H_STATE_MACH

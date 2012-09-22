
#ifndef _H_ENCODER
#define _H_ENCODER

#include <stdint.h>


class QuadEnc
{
public:
	inline QuadEnc()
		: state_m(BothLow)
	{ }

	enum Transitions
	{
		EncNone,
		EncFwd,
		EncBack
	};


	inline Transitions Check(bool ip1, bool ip2)
	{
		// Hopefully the compiler optimises the hell out this routine
		State current = (State)((ip1 ? High1 : 0) | (ip2 ? High2 : 0));
		if (current == state_m)
			return EncNone;
		State prev = state_m;
		state_m = current;
		if ((current ^ 3) == prev) // Both transitioned! Can't discern direction
			return EncNone;

		if ((current & 1) != (prev & 1)) // First io changed
		{
			return ((current & 1) ^ ((current >> 1) && 1)) ? EncFwd : EncBack;
		}
		else
		{
			// Second io changed
			return ((current & 1) ^ ((current >> 1) && 1)) ? EncBack : EncFwd;
		}
		return EncNone;
	}

protected:

	enum State
	{
		BothLow = 0,
		High1 = 1,
		High2 = 2,
		HighBoth = 3
	};
	State state_m;
};

#endif // _H_ENCODER


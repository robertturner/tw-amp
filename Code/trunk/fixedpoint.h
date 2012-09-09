

#ifndef _H_FIXED_POINT
#define _H_FIXED_POINT

extern "C"
{
#include <stdint.h>
}


template<typename B, uint8_t I>
class Q
{
public:
	typedef B q;

	inline Q() : RawVal(0) { }
	inline Q(const Q<B, I> &val) : RawVal(val.RawVal) { }
	inline Q(const q rawVal) : RawVal(rawVal) { }
	//inline Q(const float x) : RawVal((q) (x)*(1<<I) + 0.5*sign(x)) { }

	inline ~Q() { }


	inline Q<B, I> AddNoSat(const Q<B, I> val)
	{
		return Q<B, I>(RawVal + val.RawVal);
	}

	inline Q<B, I> AddSat(const Q<B, I> val)
	{
		if (sizeof(q) == 1)
		{
			return Q<B, I>((q)sat16(((int16_t)RawVal + (int16_t)val.RawVal), (int16_t)MinQ, (int16_t)MaxQ));
		}
		else if (sizeof(q) == 2)
		{
			return Q<B, I>((q)sat32(((int32_t)RawVal + (int32_t)val.RawVal), (int32_t)MinQ, (int32_t)MaxQ));
		}
	}
	inline Q<B, I> AddSat(const Q<B, I> val, const Q<B, I> min, const Q<B, I> max)
	{
		// Promotes
		if (sizeof(q) == 1)
		{
			return Q<B, I>((q)sat16(((int16_t)RawVal + (int16_t)val.RawVal), (int16_t)min.RawVal, (int16_t)max.RawVal));
		}
		else if (sizeof(q) == 2)
		{
			return Q<B, I>((q)sat32(((int32_t)RawVal + (int32_t)val.RawVal), (int32_t)min.RawVal, (int32_t)max.RawVal));
		}
	}
	inline Q<B, I> Sat(const Q<B, I> min, const Q<B, I> max)
	{
		if (sizeof(q) == 2)
		{
			return Q<B, I>(sat16(RawVal, min.RawVal, max.RawVal));
		}
		else if (sizeof(q) == 4)
		{
			return Q<B, I>(sat32(RawVal, min.RawVal, max.RawVal));
		}
	}



	inline Q<B, I> SubNoSat(const Q<B, I> val)
	{
		return Q<B, I>(RawVal - val.RawVal);
	}


	inline Q<B, I> SubSat(const Q<B, I> val)
	{
		return AddSat(Q<B, I>(-val.RawVal));
	}
	inline Q<B, I> SubSat(const Q<B, I> val, const Q<B, I> min, const Q<B, I> max)
	{
		return AddSat(Q<B, I>(-val.RawVal), min, max);
	}
	inline Q<B, I> SubSatSimple(const Q<B, I> val, const Q<B, I> min, const Q<B, I> max)
	{
		return AddSatSimple(Q<B, I>(-val.RawVal), min, max);
	}

	inline Q<B, I> MulNoSat(const Q<B, I> val)
	{
		if (sizeof(q) == 1)
		{
			return Q<B, I>((q)(((int16_t)RawVal * (int16_t)val.RawVal) >> I));
		}
		else if (sizeof(q) == 2)
		{
			return Q<B, I>((q)(((int32_t)RawVal * (int32_t)val.RawVal) >> I));
		}
	}

	inline Q<B, I> MulSat(const Q<B, I> val)
	{
		if (sizeof(q) == 1)
		{
			return Q<B, I>((q)sat16(((int32_t)RawVal * (int32_t)val.RawVal) >> I, (int16_t)MinQ, (int16_t)MaxQ));
		}
		else if (sizeof(q) == 2)
		{
			return Q<B, I>((q)sat32(((int32_t)RawVal * (int32_t)val.RawVal) >> I, (int32_t)MinQ, (int32_t)MaxQ));
		}
	}
	inline Q<B, I> MulSat(const Q<B, I> val, const Q<B, I> min, const Q<B, I> max)
	{
		if (sizeof(q) == 1)
		{
			return Q<B, I>((q)sat16(((int16_t)RawVal * (int16_t)val.RawVal) >> I, (int16_t)min.RawVal, (int16_t)min.RawVal));
		}
		else if (sizeof(q) == 2)
		{
			return Q<B, I>((q)sat32(((int32_t)RawVal * (int32_t)val.RawVal) >> I, (int32_t)min.RawVal, (int32_t)max.RawVal));
		}
	}

	inline bool operator <(
		/// Right hand side.
		Q<B, I> const& rhs) const
	{
		return RawVal < rhs.RawVal; 
	}
	inline bool operator >(
		/// Right hand side.
		Q<B, I> const& rhs) const
	{
		return RawVal > rhs.RawVal; 
	}
	inline bool operator <=(
		/// Right hand side.
		Q<B, I> const& rhs) const
	{
		return RawVal <= rhs.RawVal; 
	}
	inline bool operator >=(
		/// Right hand side.
		Q<B, I> const& rhs) const
	{
		return RawVal >= rhs.RawVal; 
	}

	inline bool operator ==(
		/// Right hand side.
		Q<B, I> const& rhs) const
	{
		return RawVal == rhs.RawVal; 
	}

#if 0
	static inline Q<B, I> FromF(const float x)
	{
		return Q<B, I>((q) (x)*(1<<I) + 0.5*sign(x) );
	}

	static inline Q<B, I> FromRaw(const q x)
	{
		return Q<B, I>(x);
	}
#endif

	static const q MaxQ = ((sizeof(q) == 1) ? 127 : 32767 );
	static const q MinQ = ((sizeof(q) == 1) ? -128 : -32768 );

	q RawVal;

protected:

	static inline int32_t sat32(const int32_t a, const int32_t min, const int32_t max) 
	{
		return ((a)>(max)?(max):( (a)<(min)?(min):(a) ) ); ///< limits a to min ...max
	}
	static inline int16_t sat16(const int16_t a, const int16_t min, const int16_t max) 
	{
		return ((a)>(max)?(max):( (a)<(min)?(min):(a) ) ); ///< limits a to min ...max
	}

	static inline Q<B, I> promoteAndSat(const Q<B, I> val, const Q<B, I> min, const Q<B, I> max)
	{
		if (sizeof(q) == 1)
		{
			return Q<B, I>((q)sat16((int16_t)val, (int16_t)min, (int16_t)max));
		}
		else if (sizeof(q) == 2)
		{
			return Q<B, I>((q)sat32((int32_t)val, (int32_t)min, (int32_t)max));
		}
	}
/*	inline int sign(const float x)
	{
		return (x < 0) ? -1 : ( (x > 0) ? 1 : 0);
	}

	inline Q<B, I> QMax()
	{
		if (sizeof(q) == 1)
		{
			return Q<B, I>(
		}
		else if (sizeof(q) == 2)
		{
			
		}
	}*/
};


#define sign(x)		((x)<0 ? -1 : ((x)>0 ? 1:0) )
#define FtoQ(val_, type_, qx_)		(Q<type_, qx_>( (val_) * (1<<(qx_)) + 0.5*sign(val_) ) )




#endif // _H_FIXED_POINT

/* mbed Microcontroller Library - CMSIS
 * Copyright (C) 2009 ARM Limited. All rights reserved.
 * 
 * A generic CMSIS include header, pulling in the appropriate
 * target specific CMSIS files 
 */

#ifndef MBED_CMSIS_H
#define MBED_CMSIS_H

#ifndef _BV

#define _BV(bit) (1 << (bit))

#endif

#if defined(TARGET_lpc17xx)
#include "LPC17xx.h"
#include "core_cm3.h"
#elif defined(TARGET_lm3sx)
#include "lm3s_cmsis.h"
#include "core_cm3.h"
#elif defined(TARGET_m051)
#include "M051Series.h"
#include "core_cm0.h"
#else
#error "CMSIS Target not recognised"
#endif


#endif

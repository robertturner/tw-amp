#
#
#
#
#
#
#



TARGET = nu-tiny-m051
ARCH_CPU = ../arm_cm0
TARGET_DEV = m051

OUTPUT_DIR = bin
OBJS_DIR = $(OUTPUT_DIR)/objs

LDSCRIPT = ../m0516.ld


C_SOURCE += 

CXX_SOURCE += bootMain.cpp \
				../bms_comms.cpp


ELFFILE = bin/$(TARGET).elf
BINFILE = bin/$(TARGET).bin
IHEXFILE = bin/$(TARGET).hex
LSSFILE = bin/$(TARGET).lss
MAPFILE = bin/$(TARGET).map


TOOLPRE = arm-none-eabi
export CC = $(TOOLPRE)-gcc
export CPPC = $(TOOLPRE)-g++
export CPP = $(TOOLPRE)-cpp
export LD = $(TOOLPRE)-ld
export OBJCOPY = $(TOOLPRE)-objcopy
export OBJDUMP = $(TOOLPRE)-objdump
export SIZE = $(TOOLPRE)-size
export NM = $(TOOLPRE)-nm
export AR = $(TOOLPRE)-ar

export TARGET_DEV

COMMON_FLAGS += -I. -I.. -DTARGET_m051 -DNO_OS -DSTRIPPED_CORE -DSHORT_VECTORS -DBOOTLOADER

include $(ARCH_CPU)/arm_cm0.mk


# -fwhole-program or -flto don't work or offer optimisation during linking.
#LINKER_FLAGS += -fwhole-program

all: dep $(OBJS) $(LSSFILE) $(BINFILE) sizeelf sizehex

ELF_DEPS += 



include ../buildrules.mk

clean:
	@echo Cleaning $(TARGET_DEV)
	@rm -r -f $(OBJS_DIR)/*	
	@rm -f $(OUTPUT_DIR)/*.hex $(OUTPUT_DIR)/*.d $(OUTPUT_DIR)/*.o $(OUTPUT_DIR)/*.elf $(OUTPUT_DIR)/*.lss $(OUTPUT_DIR)/*.map
	@rm -r -f $(OBJS_DIR)/$(ARCH_CPU)


.PHONY: os_all os_clean clean


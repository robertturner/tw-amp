


MEMORY
{
 Flash (rx) : ORIGIN = 0x00000000, LENGTH = 64k
 Ram (rwx) : ORIGIN = 0x20000000, LENGTH = 4k
}



C_Stack_Size = 280;
Stack_Size_Total = C_Stack_Size;
OUTPUT_FORMAT( "elf32-littlearm", "elf32-bigarm", "elf32-littlearm" )
OUTPUT_ARCH( arm )
ENTRY( vectors )
__FLASH_segment_start__ = ORIGIN( Flash );
__FLASH_segment_end__ = ORIGIN( Flash ) + LENGTH( Flash );
__SRAM_segment_start__ = ORIGIN( Ram );
__SRAM_segment_end__ = ORIGIN( Ram ) + LENGTH( Ram );

__stacks_top__ = __SRAM_segment_end__ - 4;
__stacks_min__ = __stacks_top__ - Stack_Size_Total;

__heap_size__ = __stacks_min__ - __heap_start__;

SECTIONS
{

 __text_start__ = . ;
 .text : {
  __privileged_code_start__ = . ;

  KEEP( *( .vectors ) )
  *( .privileged_code .privileged_code.* )
  *m0516_freertos.o( .text .text.* );



  __privileged_code_end__ = .;

  *( .os_calls_text .os_calls_text.* )
  *( .text .text.* .gnu.linkonce.t.* ) *( .plt ) *( .gnu.warning ) *( .glue_7t ) *( .glue_7 ) *( .vfp11_veneer )
  *( .rodata .rodata.* .gnu.linkonce.r.* )
  *(.ARM.extab* .gnu.linkonce.armextab.*) *(.gcc_except_table) *(.eh_frame_hdr) *(.eh_frame)
  . = ALIGN( 4 ) ; KEEP( *( .init ) ) . = ALIGN( 4 ) ; __preinit_array_start = . ; KEEP( *( .preinit_array ) ) __preinit_array_end = . ; . = ALIGN( 4 ) ; __init_array_start = . ; KEEP( *( SORT( .init_array.* ) ) ) KEEP( *( .init_array ) ) __init_array_end = . ;
  . = ALIGN( 4 ) ; KEEP( *crtbegin.o( .ctors ) ) KEEP( *( EXCLUDE_FILE( *crtend.o ) .ctors ) ) KEEP( *( SORT( .ctors.* ) ) ) KEEP( *crtend.o( .ctors ) )
  . = ALIGN( 4 ) ; *( .fini ) . = ALIGN( 4 ) ; __fini_array_start = . ; *( .fini_array ) *( SORT( .fini_array.* ) ) __fini_array_end = . ;
  *crtbegin.o( .dtors ) *( EXCLUDE_FILE( *crtend.o ) .dtors ) *( SORT( .dtors.* ) ) *crtend.o( .dtors )

 } >Flash
 __exidx_start = . ; .ARM.exidx : { *( .ARM.exidx* .gnu.linkonce.armexidx.* ) } >Flash __exidx_end = . ;
 .text.align : { . = ALIGN( 8 ) ; } >Flash
 __text_end__ = . ;



 .bss (NOLOAD) : {
  __bss_start__ = . ;
  *crt0.o( .ram_vectors )

  __user_bss_start__ = . ;
  *( .user_bss )



  __user_bss_end__ = . ;

  *( .shbss ) *( .bss .bss.* .gnu.linkonce.b.* ) *( COMMON ) *( .ram.b ) . = ALIGN( 8 ) ;

  __bss_end__ = . ;
 } >Ram AT>Flash


 .data : {
  __data_start__ = . ;
  KEEP( *( .jcr ) ) *( .got.plt ) *( .got ) *( .shdata ) *( .data .data.* .gnu.linkonce.d.* ) *( .ram ) . = ALIGN( 8 ) ;
  __data_end__ = . ;
 } >Ram AT>Flash

 __data_init_start__ = LOADADDR( .data ) ;


 . = ALIGN( 8 ) ;
 __heap_start__ = . ;

 .stab 0 (NOLOAD) : { *(.stab) } .stabstr 0 (NOLOAD) : { *(.stabstr) } .debug 0 : { *(.debug) } .line 0 : { *(.line) } .debug_srcinfo 0 : { *(.debug_srcinfo) } .debug_sfnames 0 : { *(.debug_sfnames) } .debug_aranges 0 : { *(.debug_aranges) } .debug_pubnames 0 : { *(.debug_pubnames) } .debug_info 0 : { *(.debug_info .gnu.linkonce.wi.*) } .debug_abbrev 0 : { *(.debug_abbrev) } .debug_line 0 : { *(.debug_line) } .debug_frame 0 : { *(.debug_frame) } .debug_str 0 : { *(.debug_str) } .debug_loc 0 : { *(.debug_loc) } .debug_macinfo 0 : { *(.debug_macinfo) } .debug_weaknames 0 : { *(.debug_weaknames) } .debug_funcnames 0 : { *(.debug_funcnames) } .debug_typenames 0 : { *(.debug_typenames) } .debug_varnames 0 : { *(.debug_varnames) } .debug_pubtypes 0 : { *(.debug_pubtypes) } .debug_ranges 0 : { *(.debug_ranges) } .note.gnu.arm.ident 0 : { KEEP( *( .note.gnu.arm.ident ) ) } .ARM.attributes 0 : { KEEP( *( .ARM.attributes ) ) KEEP( *( .gnu.attributes ) ) } /DISCARD/ : { *( .note.GNU-stack ) }
}
SECTIONS
{
}

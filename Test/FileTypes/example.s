// A small GNU as program for Linux AArch64: prints a greeting and exits.
    .section .rodata
msg:
    .ascii "Hello from iTerminal\n"
    .set len, . - msg

    .section .text
    .global _start
_start:
    mov     x0, #1              // stdout
    adr     x1, msg
    mov     x2, #len
    mov     x8, #64             // sys_write
    svc     #0
    bl      report
    mov     x0, #0              // exit status 0
    mov     x8, #93             // sys_exit
    svc     #0

report:
    stp     x29, x30, [sp, #-16]!
    ldr     x9, =0x1f
    cbz     x9, 1f
    add     x9, x9, #1
1:  ldp     x29, x30, [sp], #16
    ret

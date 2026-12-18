param(
  [string]$CMSIS="$HOME\STM32Cube\Repository\STM32Cube_FW_F4_V1.28.3\Drivers\CMSIS",
  [string]$Bin=""
)
$ErrorActionPreference="Stop"
if (!$Bin) {
  $Bin=(Get-ChildItem C:\ST -Filter arm-none-eabi-gcc.exe -Recurse | Select-Object -First 1).DirectoryName
}
if (!$Bin) {throw "ARM GCC bulunamadi"}
$dev="$CMSIS\Device\ST\STM32F4xx"
Push-Location $PSScriptRoot
try {
 foreach ($role in 'TX','RX','PC') {
   & "$Bin\arm-none-eabi-gcc.exe" -mcpu=cortex-m4 -mthumb -mfloat-abi=soft -Os -g -Wall -Wextra -Werror -ffunction-sections -fdata-sections -DSTM32F407xx "-DROLE_$role" "-I$CMSIS\Include" "-I$dev\Include" main.c kou.c "$dev\Source\Templates\system_stm32f4xx.c" "$dev\Source\Templates\gcc\startup_stm32f407xx.s" -T f407.ld -nostartfiles '--specs=nosys.specs' '-Wl,--gc-sections' -o "$role.elf"
   if ($LASTEXITCODE) {throw "GCC: $role"}
   & "$Bin\arm-none-eabi-objcopy.exe" -O ihex "$role.elf" "$role.hex"
   if ($LASTEXITCODE) {throw "HEX: $role"}
   & "$Bin\arm-none-eabi-size.exe" "$role.elf"
 }
} finally { Pop-Location }

$ErrorActionPreference = 'Stop'
Add-Type -Path (Join-Path $env:TEMP 'cecil\pkg\lib\netstandard2.0\Mono.Cecil.dll')
$root = 'C:\Users\ryanf\Desktop\FMSuperScout-1.5.0-fm27.1-windows-x64'
$dll = Join-Path $root 'dist\reader\FMSuperScout.Reader.dll'
$bakDll = Join-Path $root 'dist\reader-fm27.2.1-backup\FMSuperScout.Reader.dll'
Copy-Item $bakDll $dll -Force
"restored original from backup ($((Get-Item $dll).Length) bytes)"

$asm = [Mono.Cecil.AssemblyDefinition]::ReadAssembly($dll, [Mono.Cecil.ReaderParameters]@{ InMemory = $true })
$fields = $asm.MainModule.Types | Where-Object { $_.FullName -eq 'FMSuperScout.Fields' }
$cctor = $fields.Methods | Where-Object { $_.Name -eq '.cctor' }
$dumper = $asm.MainModule.Types | Where-Object { $_.FullName -eq 'FMSuperScout.Dumper' }
$rs = $dumper.Methods | Where-Object { $_.Name -eq 'ReadStaff' }

# --- 1) Fields..cctor: rebuild StaffAttrs with 21 entries (drop 2 legacy GK keys, add Authority) ---
$entries = @(
  @('Aanvallen',34), @('Verdedigen',35), @('Fitheid',36), @('Balbezit',37),
  @('Technisch',38), @('Tactisch',39), @('Standaardsituaties',51),
  @('Vastberadenheid',13), @('Man-management',30), @('Motiveren',31),
  @('Oordeel_vermogen',28), @('Oordeel_potentie',29), @('Oordeel_staf',50),
  @('Onderhandelen',49), @('Tactische_kennis',33), @('Fysiotherapie',32),
  @('Sportwetenschap',47), @('Data_analyse',44), @('Jeugd',12),
  @('KV_reflexen',27), @('Authority',4)
)

$instrs = $cctor.Body.Instructions
$stsfld = $instrs | Where-Object { $_.OpCode -eq [Mono.Cecil.Cil.OpCodes]::Stsfld -and $_.Operand.Name -eq 'StaffAttrs' } | Select-Object -First 1
if (-not $stsfld) { throw 'stsfld StaffAttrs not found' }
$stIdx = $instrs.IndexOf($stsfld)
$newarrIdx = -1
for ($i = $stIdx - 1; $i -ge 0; $i--) { if ($instrs[$i].OpCode -eq [Mono.Cecil.Cil.OpCodes]::Newarr) { $newarrIdx = $i; break } }
$sizeIdx = $newarrIdx - 1
"cctor StaffAttrs array: size idx $sizeIdx ($($instrs[$sizeIdx].Operand)), newarr idx $newarrIdx, stsfld idx $stIdx"

$tupleType = $instrs[$newarrIdx].Operand
$ctorRef = $instrs | Where-Object { $_.OpCode -eq [Mono.Cecil.Cil.OpCodes]::Newobj -and $_.Operand.ToString() -like '*ValueTuple*ctor*' } | Select-Object -First 1
$ctor = $ctorRef.Operand
$after = $stsfld.Next
$il = $cctor.Body.GetILProcessor()
$toRemove = @()
for ($i = $sizeIdx; $i -le $stIdx; $i++) { $toRemove += $instrs[$i] }
foreach ($ins in $toRemove) { $il.Remove($ins) }

$newInstrs = @()
$newInstrs += [Mono.Cecil.Cil.Instruction]::Create([Mono.Cecil.Cil.OpCodes]::Ldc_I4, $entries.Count)
$newInstrs += [Mono.Cecil.Cil.Instruction]::Create([Mono.Cecil.Cil.OpCodes]::Newarr, $tupleType)
for ($k = 0; $k -lt $entries.Count; $k++) {
  $newInstrs += [Mono.Cecil.Cil.Instruction]::Create([Mono.Cecil.Cil.OpCodes]::Dup)
  $newInstrs += [Mono.Cecil.Cil.Instruction]::Create([Mono.Cecil.Cil.OpCodes]::Ldc_I4, $k)
  $newInstrs += [Mono.Cecil.Cil.Instruction]::Create([Mono.Cecil.Cil.OpCodes]::Ldstr, [string]$entries[$k][0])
  $newInstrs += [Mono.Cecil.Cil.Instruction]::Create([Mono.Cecil.Cil.OpCodes]::Ldc_I4, [int]$entries[$k][1])
  $newInstrs += [Mono.Cecil.Cil.Instruction]::Create([Mono.Cecil.Cil.OpCodes]::Newobj, $ctor)
  $newInstrs += [Mono.Cecil.Cil.Instruction]::Create([Mono.Cecil.Cil.OpCodes]::Stelem_Any, $tupleType)
}
$newInstrs += [Mono.Cecil.Cil.Instruction]::Create([Mono.Cecil.Cil.OpCodes]::Stsfld, $stsfld.Operand)
foreach ($ins in $newInstrs) { $il.InsertBefore($after, $ins) }
"Fields..cctor rebuilt with $($entries.Count) entries"

# --- 2) Dumper: add IsRawStaffAttr(string key) (Jeugd, Authority) and use it in ReadStaff ---
$eq = $rs.Body.Instructions | Where-Object { $_.OpCode -eq [Mono.Cecil.Cil.OpCodes]::Call -and $_.Operand.Name -eq 'op_Equality' -and $_.Operand.DeclaringType.FullName -eq 'System.String' } | Select-Object -First 1
if (-not $eq) { throw 'String.op_Equality call not found in ReadStaff' }
$opEq = $eq.Operand
$ldstrJeugd = $rs.Body.Instructions | Where-Object { $_.OpCode -eq [Mono.Cecil.Cil.OpCodes]::Ldstr -and $_.Operand -eq 'Jeugd' } | Select-Object -First 1
if (-not $ldstrJeugd) { throw 'ldstr Jeugd not found in ReadStaff' }

$m = New-Object Mono.Cecil.MethodDefinition('IsRawStaffAttr', [Mono.Cecil.MethodAttributes]'Private, Static, HideBySig', $asm.MainModule.TypeSystem.Boolean)
$p = New-Object Mono.Cecil.ParameterDefinition('key', [Mono.Cecil.ParameterAttributes]::None, $asm.MainModule.TypeSystem.String)
$m.Parameters.Add($p)
$body = $m.Body
$body.InitLocals = $false
$body.MaxStackSize = 4
$mil = $body.GetILProcessor()
$trueLbl = [Mono.Cecil.Cil.Instruction]::Create([Mono.Cecil.Cil.OpCodes]::Ldc_I4_1)
$insList = @(
  [Mono.Cecil.Cil.Instruction]::Create([Mono.Cecil.Cil.OpCodes]::Ldarg_0),
  [Mono.Cecil.Cil.Instruction]::Create([Mono.Cecil.Cil.OpCodes]::Ldstr, 'Jeugd'),
  [Mono.Cecil.Cil.Instruction]::Create([Mono.Cecil.Cil.OpCodes]::Call, $opEq),
  [Mono.Cecil.Cil.Instruction]::Create([Mono.Cecil.Cil.OpCodes]::Brtrue, $trueLbl),
  [Mono.Cecil.Cil.Instruction]::Create([Mono.Cecil.Cil.OpCodes]::Ldarg_0),
  [Mono.Cecil.Cil.Instruction]::Create([Mono.Cecil.Cil.OpCodes]::Ldstr, 'Authority'),
  [Mono.Cecil.Cil.Instruction]::Create([Mono.Cecil.Cil.OpCodes]::Call, $opEq),
  [Mono.Cecil.Cil.Instruction]::Create([Mono.Cecil.Cil.OpCodes]::Brtrue, $trueLbl),
  [Mono.Cecil.Cil.Instruction]::Create([Mono.Cecil.Cil.OpCodes]::Ldc_I4_0),
  [Mono.Cecil.Cil.Instruction]::Create([Mono.Cecil.Cil.OpCodes]::Ret),
  $trueLbl,
  [Mono.Cecil.Cil.Instruction]::Create([Mono.Cecil.Cil.OpCodes]::Ret)
)
foreach ($ins in $insList) { $mil.Append($ins) }
$dumper.Methods.Add($m)

$rsIl = $rs.Body.GetILProcessor()
$rsIl.Replace($ldstrJeugd, [Mono.Cecil.Cil.Instruction]::Create([Mono.Cecil.Cil.OpCodes]::Call, $m))
$rsIl.Remove($eq)

# --- 3) ReadStaff: append Adaptability from person + 0x70 (PERO_ADAPTABILITY) after the loop ---
$u8 = $rs.Body.Instructions | Where-Object { $_.OpCode -eq [Mono.Cecil.Cil.OpCodes]::Callvirt -and $_.Operand.Name -eq 'U8' } | Select-Object -First 1
$clamp = $rs.Body.Instructions | Where-Object { $_.OpCode -eq [Mono.Cecil.Cil.OpCodes]::Call -and $_.Operand.Name -eq 'ClampAttr' } | Select-Object -First 1
$ldfldAttrs = $rs.Body.Instructions | Where-Object { $_.OpCode -eq [Mono.Cecil.Cil.OpCodes]::Ldfld -and $_.Operand.Name -eq 'StaffAttrs' } | Select-Object -First 1
$setItem = $rs.Body.Instructions | Where-Object { $_.OpCode -eq [Mono.Cecil.Cil.OpCodes]::Callvirt -and $_.Operand.Name -eq 'set_Item' } | Select-Object -First 1
if (-not $u8 -or -not $clamp -or -not $ldfldAttrs -or -not $setItem) { throw 'refs for Adaptability insertion missing' }

$i168 = -1
for ($i = 0; $i -lt $rs.Body.Instructions.Count; $i++) {
  $ins = $rs.Body.Instructions[$i]
  if ($ins.OpCode -eq [Mono.Cecil.Cil.OpCodes]::Ldc_I4 -and [int]$ins.Operand -eq 168) { $i168 = $i; break }
  if ($ins.OpCode -eq [Mono.Cecil.Cil.OpCodes]::Ldc_I4_S -and [int]$ins.Operand -eq 168) { $i168 = $i; break }
}
if ($i168 -lt 0) { throw 'contract offset 168 not found in ReadStaff' }
$insertAt = $rs.Body.Instructions[$i168 - 2]
"insert Adaptability before: $($insertAt.OpCode) (idx $($i168 - 2))"

$adap = @(
  [Mono.Cecil.Cil.Instruction]::Create([Mono.Cecil.Cil.OpCodes]::Ldloc_0),
  [Mono.Cecil.Cil.Instruction]::Create([Mono.Cecil.Cil.OpCodes]::Ldfld, $ldfldAttrs.Operand),
  [Mono.Cecil.Cil.Instruction]::Create([Mono.Cecil.Cil.OpCodes]::Ldstr, 'Adaptability'),
  [Mono.Cecil.Cil.Instruction]::Create([Mono.Cecil.Cil.OpCodes]::Ldarg_0),
  [Mono.Cecil.Cil.Instruction]::Create([Mono.Cecil.Cil.OpCodes]::Ldarg_1),
  [Mono.Cecil.Cil.Instruction]::Create([Mono.Cecil.Cil.OpCodes]::Ldc_I4_S, [sbyte]112),
  [Mono.Cecil.Cil.Instruction]::Create([Mono.Cecil.Cil.OpCodes]::Conv_I8),
  [Mono.Cecil.Cil.Instruction]::Create([Mono.Cecil.Cil.OpCodes]::Add),
  [Mono.Cecil.Cil.Instruction]::Create([Mono.Cecil.Cil.OpCodes]::Callvirt, $u8.Operand),
  [Mono.Cecil.Cil.Instruction]::Create([Mono.Cecil.Cil.OpCodes]::Call, $clamp.Operand),
  [Mono.Cecil.Cil.Instruction]::Create([Mono.Cecil.Cil.OpCodes]::Callvirt, $setItem.Operand)
)
foreach ($ins in $adap) { $rsIl.InsertBefore($insertAt, $ins) }
"ReadStaff: Adaptability from person+0x70 inserted"

$tmp = $dll + '.patched'
$asm.Write($tmp)
$asm.Dispose()
Copy-Item $tmp $dll -Force
Remove-Item $tmp -Force
"written: $dll ($((Get-Item $dll).Length) bytes)"


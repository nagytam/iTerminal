(* A small Modula-2 program: totals some amounts and prints a greeting. *)
MODULE Totals;

FROM InOut IMPORT WriteString, WriteLn, WriteInt;

CONST
  Count = 5;

TYPE
  Amounts = ARRAY [1..Count] OF INTEGER;

VAR
  values: Amounts;
  total, i: INTEGER;

PROCEDURE Sum(VAR a: Amounts): INTEGER;
VAR
  s, k: INTEGER;
BEGIN
  s := 0;
  FOR k := 1 TO Count DO
    s := s + a[k]    (* add each amount *)
  END;
  RETURN s
END Sum;

BEGIN
  WriteString("Hello from iTerminal"); WriteLn;
  FOR i := 1 TO Count DO
    values[i] := i * 10
  END;
  total := Sum(values);
  IF total > 100 THEN
    WriteString("Total is large: ")
  ELSIF total = 0 THEN
    WriteString('nothing')
  ELSE
    WriteString("Total: ")
  END;
  WriteInt(total, 0); WriteLn;
  REPEAT
    total := total DIV 2
  UNTIL total < 10;
  CASE total OF
    0: WriteString("zero")
  | 1..9: WriteString("small")
  ELSE
    WriteString("other")
  END
END Totals.

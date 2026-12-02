-- A small Ada program: totals some amounts and prints a greeting.
with Ada.Text_IO; use Ada.Text_IO;

procedure Totals is
   subtype Index is Positive range 1 .. 5;
   type Amounts is array (Index) of Float;

   Values : Amounts := (1.5, 2.0, 32.5, -0.4, 10.0);
   Total  : Float := 0.0;

   function Sum (A : Amounts) return Float is
      S : Float := 0.0;
   begin
      for I in A'Range loop
         S := S + A (I);   -- add each amount
      end loop;
      return S;
   end Sum;

begin
   Put_Line ("Hello from iTerminal");
   Total := Sum (Values);
   if Total > 40.0 then
      Put_Line ("Total is large: " & Float'Image (Total));
   elsif Total = 0.0 then
      Put_Line ("nothing");
   else
      Put_Line ("Total is small; ""small"" indeed");
   end if;

   case Integer (Total) is
      when 0      => Put_Line ("zero");
      when 1 .. 9 => Put_Line ("single digit");
      when others => Put_Line ("other");
   end case;
end Totals;

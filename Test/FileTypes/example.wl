(* iTerminal example: a Wolfram Language package with a public function, a private helper and a test. *)

BeginPackage["Squares`"];

SquaresSum::usage = "SquaresSum[n] is the sum of the first n squares, n (n + 1) (2 n + 1) / 6.";

Begin["`Private`"];

(* The direct sum, for checking the closed form. *)
directSum[n_Integer?Positive] := Sum[k^2, {k, 1, n}];

SquaresSum[n_Integer?NonNegative] := Module[{m = n},
  m (m + 1) (2 m + 1) / 6
];

SquaresSum[n_] := (Message[SquaresSum::int, n]; $Failed);

End[];
EndPackage[];

(* A checked example, with a string that contains escaped quotes and a comment marker. *)
Print["sum of the first 10 squares: ", Squares`SquaresSum[10], " (\"expected\" 385)"];

Module[{results = Table[Squares`SquaresSum[n] == Squares`Private`directSum[n], {n, 1, 20}]},
  If[And @@ results, Print["closed form agrees for n = 1 .. 20"], Print["mismatch"]]
];

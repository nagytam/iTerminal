REM A small classic BASIC program: a greeting, a loop and a running total.
10 CLS
20 PRINT "Hello from iTerminal"
30 DIM amounts(5) AS DOUBLE
40 DATA 1.5, 2, 32.5, -0.4, 10
50 FOR i = 1 TO 5
60   READ amounts(i)
70 NEXT i
80 total = 0
90 FOR i = 1 TO 5
100  total = total + amounts(i)   ' add each amount
110 NEXT i
120 IF total > 40 THEN PRINT "Total is large: "; total ELSE PRINT "Total is small"
130 GOSUB 200
140 END
200 REM subroutine: print the average
210 avg = total / 5
220 PRINT USING "Average: ##.###"; avg
230 RETURN

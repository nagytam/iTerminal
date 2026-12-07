# Gnuplot script: a damped sine wave and its envelope, written as a PNG.
reset
set terminal pngcairo size 800,500 enhanced font 'Sans,11'
set output 'damped.png'

set title "Damped oscillation"
set xlabel "t (s)"
set ylabel "amplitude"
set xrange [0:20]
set yrange [-1.2:1.2]
set grid
set key top right
set samples 400

decay = 0.2
freq = 1.5
f(x) = exp(-decay * x) * sin(freq * x)
envelope(x) = exp(-decay * x)

plot f(x) with lines linecolor rgb "#1f77b4" linewidth 2 title "signal", \
     envelope(x) with lines dashtype 2 linecolor rgb "#d62728" title "envelope", \
     -envelope(x) with lines dashtype 2 linecolor rgb "#d62728" notitle

# Fit the decay to measured points in a data block, then print the fitted rate.
$DATA << EOD
1 0.74
2 0.55
3 0.40
4 0.30
EOD
g(x) = a * exp(-b * x)
fit g(x) $DATA using 1:2 via a, b
print sprintf("fitted decay rate: %.3f", b)

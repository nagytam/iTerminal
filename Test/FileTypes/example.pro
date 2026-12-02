% A small Prolog program: family relations and a list of totals.
/* A block comment
   runs over several lines. */

:- module(family, [ancestor/2]).
:- dynamic visited/1.

parent(tom, bob).
parent(bob, ann).
parent(bob, pat).
parent(pat, jim).

ancestor(X, Y) :- parent(X, Y).
ancestor(X, Y) :- parent(X, Z), ancestor(Z, Y).

% Sums a list of numbers; an empty list sums to 0.
total([], 0).
total([H|T], Sum) :-
    total(T, Rest),
    Sum is H + Rest.

report(Amounts) :-
    total(Amounts, Sum),
    findall(Y, ancestor(tom, Y), Descendants),
    length(Descendants, Count),
    format("Total ~d over ~d items~n", [Sum, Count]),
    ( Sum > 100 -> writeln('It''s large') ; writeln("It's small") ),
    assertz(visited(Amounts)).

:- initialization(report([1.5, 2, 3.25e1, 10])).

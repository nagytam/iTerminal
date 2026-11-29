using Microsoft.VisualStudio.TestTools.UnitTesting;

// Method-level parallelism with one worker per processor (Workers = 0), as in the other studio test projects.
[assembly: Parallelize(Workers = 0, Scope = ExecutionScope.MethodLevel)]

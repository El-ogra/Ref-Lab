using Xunit;

// The messages of the interface are resolved through a resolver that holds the
// dictionary of the running interface in a static field, and a test class
// installs the dictionary of its language in it. The classes are therefore not
// independent of one another, so the suite runs without parallelism: the
// language of the messages is decided by the class that runs, and not by the
// order in which the classes happen to run.
[assembly: CollectionBehavior(DisableTestParallelization = true)]
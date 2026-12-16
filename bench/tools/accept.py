#!/usr/bin/env python3
"""Runs the acceptance tests of a task against the solution in BENCH_APP, already built in Release, and prints one JSON object:
{"tests": {<name>: "passed" | "failed" | "error"}, "messages": {<name>: <the end of its failure>}}.
  accept.py <task folder> | existing     the tests of a task, or those of what the API did before the first task."""
import json
import pathlib
import sys
import unittest

sys.path[:0] = [str(pathlib.Path(__file__).resolve().parent), sys.argv[1]]
import harness  # noqa: E402


class Result(unittest.TestResult):
    def __init__(self):
        super().__init__()
        self.tests, self.messages = {}, {}

    def note(self, test, outcome, error=None):
        # A class whose setUpClass failed has no test: its name says which class could not start.
        name = test.id().replace("acceptance.", "").replace("harness.", "")
        self.tests[name] = outcome if self.tests.get(name) in (None, "passed") else self.tests[name]
        if error:
            self.messages[name] = self._exc_info_to_string(error, test)[-1500:] if hasattr(test, "failureException") else repr(error[1])[-1500:]

    def addSuccess(self, test):
        self.note(test, "passed")

    def addFailure(self, test, err):
        self.note(test, "failed", err)

    def addError(self, test, err):
        self.note(test, "error", err)

    def addSubTest(self, test, subtest, err):
        if err:
            self.note(test, "failed", err)


result = Result()
loader = unittest.defaultTestLoader
if sys.argv[1] == "existing":
    loader.loadTestsFromTestCase(harness.ExistingBehaviorTests).run(result)
else:
    import acceptance
    loader.loadTestsFromModule(acceptance).run(result)
print(json.dumps({"tests": result.tests, "messages": result.messages}, indent=1))

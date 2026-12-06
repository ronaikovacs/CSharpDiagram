// Extension-host entry for the integration tests: runs the cases with Mocha (no globals, so the file bundles cleanly).
import Mocha from "mocha";
import { cases } from "./extension.e2e";

export function run(): Promise<void> {
  const mocha = new Mocha({ timeout: 60_000, color: true });
  for (const [name, test] of cases) {
    mocha.suite.addTest(new Mocha.Test(name, test));
  }

  return new Promise((resolve, reject) => {
    mocha.run((failures) => (failures > 0 ? reject(new Error(`${failures} integration test(s) failed`)) : resolve()));
  });
}

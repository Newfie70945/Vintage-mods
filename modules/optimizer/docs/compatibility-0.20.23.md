# Repository Optimizer compatibility and Suite 1.2.56

The paired Suite 1.2.56 admin-tools DLL has SHA-256 `4f222ce8b64262296d12c2773a6c4adf78f5631a27a50e022ceea90d5816ba23`.
Optimizer recognizes that DLL for the audited OreShield prefix on the native
bulk block-update method. It still checks the exact target, Harmony owner,
patch kind and handler. Independently rebuilt Suite DLLs may have a different
hash and retain the normal conflict checks.

The 1.1.13 package is built from the repository’s preview source. The separately
published ModDB Optimizer 1.1.12 is a different build with its own release history.

The combined 1.2.56 performance preview package also recognizes the paired
Suite DLL with SHA-256 `ef42e3de287ebf89f5aee3d7beb9a520aace165f0defb9f8559db6a126832cd7`.

# Third-party notices

Xplore incorporates or derives data and algorithms from the projects below. The
original Xplore work remains under the MIT license in `LICENSE`; derived code and
data retain their upstream license terms.

## Gemmi — Mozilla Public License 2.0

- Project: <https://github.com/project-gemmi/gemmi>
- Derived files: `src/AnomalousData.cs`, `src/XrdAnomalous.cs`, and the
  Hermann-Mauguin mapping in `src/SpaceGroupData.cs`
- Upstream code: `src/fprime.cpp` and the Hermann-Mauguin mapping in
  `src/symmetry.cpp`
- License: Mozilla Public License, version 2.0
- Full license: [`LICENSES/MPL-2.0.txt`](LICENSES/MPL-2.0.txt)
- License URL: <https://mozilla.org/MPL/2.0/>

The source code for these derived files is provided in this repository under
MPL-2.0. They may be combined with the separately licensed Xplore files as a
larger work.

## spglib — BSD 3-Clause License

- Project: <https://github.com/spglib/spglib>
- Derived data: `src/SpaceGroupData.cs` (230-space-group generator table, derived
  from the symmetry operations in `src/spg_database.c`) and `src/SpaceGroupStandardData.cs`
  (standard-setting Hermann-Mauguin symbol aliases derived from the same source)
- License: BSD 3-Clause
- Full license: [`LICENSES/spglib-BSD-3-Clause.txt`](LICENSES/spglib-BSD-3-Clause.txt)
- The generator table was rebuilt from spglib's standard-setting operations so
  that each space group's full operation set is identical; the table is covered
  by spglib's BSD 3-Clause terms.

## pymatgen — MIT License

- Project: <https://github.com/materialsproject/pymatgen>
- Derived file: `src/ScatteringData.cs`
- Upstream data: `analysis/diffraction/atomic_scattering_params.json`
- Copyright (c) 2011-2012 MIT & The Regents of the University of California,
  through Lawrence Berkeley National Laboratory
- Full license: [`LICENSES/pymatgen-MIT.txt`](LICENSES/pymatgen-MIT.txt)

## Example data and structures

Attribution and license information for the example XRD patterns and CIF files
is retained in `examples/public-xrd/README.md` and `examples/cif/README.md`.

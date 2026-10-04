# Permanent detector leads

Owner request recorded 2026-10-03: keep the black COM/negative and red V/ohm/positive cables and probes with the detector, including its resting presentation.

The supplied multimeter body mesh and textures are retained. `MeterTestLeads` adds authored blockout sockets, insulated probe grips, metal contacts, small COM/V-ohm labels and two curved LineRenderer cables. The component, accessory transforms and materials are serialized in Main and in `Prefabs/Tools/Training/Multimeter_WithLeads.prefab`. The complete prefab is a reusable visual assembly; gameplay input remains in the existing workshop presenter.

Contact exercises reposition the same probes and redraw each cable between its own socket and probe. Resting restores their local positions. No exercise-only duplicate probes replace this assembly, and completing a lamp task does not hide the leads.

Red/black/metal materials use URP Lit. The additions are original project-authored primitives and lines, with no new downloaded model or texture. Exact socket art, probe details, electrical wording and target-phone performance remain review work.

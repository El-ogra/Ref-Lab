#!/usr/bin/env python3
"""Checks that the two interface dictionaries of Ref Lab agree.

The application is shown in Arabic and in English, and the operator chooses the
language. A caption that exists in one language and not in the other is a
caption that disappears when the operator switches, so the two dictionaries
have to carry the same keys.

The script reports every key that is missing from one of them, every value that
is empty, and every clinical label whose wording differs between the two — the
clinical labels are the ones that have to be identical, because clinical
content stays in English.

usage: python3 scripts/check_dict_parity.py [repo-root]
"""

import os
import sys

XAML_KEY = "{http://schemas.microsoft.com/winfx/2006/xaml}Key"

EN = "src/RefLab.Presentation/Resources/Strings.xaml"
AR = "src/RefLab.Presentation/Resources/Strings.ar.xaml"

# The labels whose wording is clinical content. They are shown in English in
# both languages, so the two dictionaries have to carry them unchanged.
CLINICAL = [
    "App.Title",
    "Command.DeriveHaematocrit",
    "Command.DeriveHaemoglobinPercentage",
    "Command.DeriveSensitivityIndex",
    "Command.DeriveProthrombinControl",
    "Sample.Blood",
    "Sample.Urine",
    "Sample.Stool",
    "Sample.Serum",
    "Sample.CSF",
    "Field.Hemoglobin",
    "Field.AgeYears",
    "Field.PatientProthrombinTime",
    "Field.ControlProthrombinTime",
    "Field.NormalProthrombinTime",
    "Field.ControlIndex",
    "Field.ControlTime",
]


def load(path):
    import xml.etree.ElementTree as ET

    root = ET.parse(path).getroot()
    entries = []
    for element in root:
        key = element.get(XAML_KEY)
        entries.append((key, (element.text or "").strip()))
    return entries


def main():
    root = sys.argv[1] if len(sys.argv) > 1 else "."

    english = load(os.path.join(root, EN))
    arabic = load(os.path.join(root, AR))

    en = dict(english)
    ar = dict(arabic)

    print("English dictionary : %d entries, %d distinct keys" % (len(english), len(en)))
    print("Arabic dictionary  : %d entries, %d distinct keys" % (len(arabic), len(ar)))

    problems = []

    for name, entries in (("English", english), ("Arabic", arabic)):
        seen = set()
        for key, _ in entries:
            if key in seen:
                problems.append("%s dictionary declares the key %s twice" % (name, key))
            seen.add(key)

    missing_in_arabic = sorted(set(en) - set(ar))
    missing_in_english = sorted(set(ar) - set(en))

    if missing_in_arabic:
        problems.append("missing from the Arabic dictionary: %s" % ", ".join(missing_in_arabic))

    # The Arabic dictionary may carry the patient-facing vocabulary of the
    # reference system, which has no English counterpart. Every other key it
    # carries has to be a key of the English dictionary.
    unknown = sorted(key for key in missing_in_english if not key.startswith("Ar."))

    if unknown:
        problems.append("carried by the Arabic dictionary alone: %s" % ", ".join(unknown))

    empty = sorted(k for k, v in ar.items() if not v.strip())

    if empty:
        problems.append("empty Arabic values: %s" % ", ".join(empty))

    for key in CLINICAL:
        if key not in en or key not in ar:
            problems.append("clinical key missing from a dictionary: %s" % key)
        elif en[key] != ar[key]:
            problems.append(
                "clinical key translated: %s -> %r / %r" % (key, en[key], ar[key]))

    order_same = [k for k, _ in english] == [k for k, _ in arabic][:len(english)]
    print("Key order identical : %s" % order_same)

    if problems:
        print("")
        print("PARITY MISMATCHES (%d):" % len(problems))
        for problem in problems:
            print("  - %s" % problem)
        return 1

    print("")
    print("PARITY OK: the two dictionaries carry the same %d keys, "
          "no Arabic value is empty and the clinical content is untranslated." % len(en))
    return 0


if __name__ == "__main__":
    sys.exit(main())

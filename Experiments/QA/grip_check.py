"""Offline straight-line braking fixtures. Run with Python 3 or add --test."""
import argparse
import math
import unittest

ENTRY = 30 / 3.6  # m/s
HOLD = 0.6        # NwhTrial switches to hold at this forward speed
BASE_A = 5.0      # synthetic deceleration in m/s²


def fixture(kmh, a=BASE_A, above_entry=None):
    """Integrate a constant deceleration per interval. Return (m/s, path m)."""
    start = kmh / 3.6
    points = [(start, 0.0)]
    for end in (ENTRY, 4.0, HOLD, 0.0):
        v, x = points[-1]
        if v > end:
            rate = above_entry if v > ENTRY and above_entry is not None else a
            points.append((end, x + (v*v - end*end) / (2*rate)))
    return points


def summarize(points, *, valid, brake, start=ENTRY):
    """Path from a covered speed to 0.6 m/s in one straight service stop."""
    if not math.isfinite(start) or start <= HOLD:
        raise ValueError("invalid speed window")
    if not valid or brake != "service":
        raise ValueError("invalid run or different brake")
    if len(points) < 2 or points[0][1] != 0:
        raise ValueError("missing brake onset or path origin")
    if any(not math.isfinite(n) or n < 0 for row in points for n in row):
        raise ValueError("invalid speed or distance")
    if any(v <= w or x >= y for (v, x), (w, y) in zip(points, points[1:])):
        raise ValueError("speed must fall and path must increase")

    def crossing(target):
        for (v, x), (w, y) in zip(points, points[1:]):
            if v >= target >= w:
                # Linear in v² for constant deceleration between samples.
                return x + (y-x) * (v*v - target*target) / (v*v - w*w)
        raise ValueError("incomplete speed window")

    distance = crossing(HOLD) - crossing(start)
    v = points[0][0]
    # Even a complete window from a faster launch is diagnostic only.
    matched = math.isclose(v, ENTRY, rel_tol=0, abs_tol=1e-6)
    return distance, matched


def demo():
    print("Synthetic only | fixed 30 km/h baseline at 5 m/s^2 | distances in metres")
    print("Case                    km/h   Full   Scaled   30 to 2.16 km/h   Entry")
    for label, points in [
        ("Baseline", fixture(30)),
        ("Weaker braking", fixture(30, 4)),
        ("Speed change only", fixture(45)),
        ("Stronger but faster", fixture(45, 6.25)),
        ("Weaker above 30 only", fixture(45, above_entry=4)),
        ("Under target", fixture(25.56)),
    ]:
        v, total = points[0][0], points[-1][1]
        scaled = total * (ENTRY/v)**2
        print(f"{label:23} {v*3.6:5.2f} {total:6.3f} {scaled:8.3f}", end=" ")
        try:
            d, matched = summarize(points, valid=True, brake="service")
            print(f"{d:16.3f}   {'matched' if matched else 'diagnostic only'}")
        except ValueError as error:
            print(f"          REJECT   {error}")
    # Full.log lines 294 and 328. These velocities are driving snapshots only.
    snow, winter = math.hypot(-0.65, 6.85), math.hypot(-0.47, 4.94)
    print(f"Snapshot speeds, snow {snow:.3f} and Winter {winter:.3f} m/s.")
    print(f"If used as entries at equal constant deceleration, full distance ratio "
          f"{(snow/winter)**2:.3f}. Neither snapshot records brake onset.")


class Checks(unittest.TestCase):
    def compare(self, points):
        return summarize(points, valid=True, brake="service")

    def test_fixed_baseline_and_lower_deceleration(self):
        d, matched = self.compare(fixture(30))
        self.assertTrue(matched)
        self.assertAlmostEqual(d, 6.9084444444)
        self.assertAlmostEqual(self.compare(fixture(30, 4))[0] / d, 1.25)

    def test_speed_confound(self):
        ref, fast = fixture(30), fixture(45)
        self.assertAlmostEqual(fast[-1][1] / ref[-1][1], 2.25)
        d, matched = self.compare(fast)
        self.assertFalse(matched)
        self.assertAlmostEqual(d, self.compare(ref)[0])

    def test_reversed_ranking(self):
        ref, fast = fixture(30), fixture(45, 6.25)
        self.assertGreater(fast[-1][1], ref[-1][1])
        self.assertAlmostEqual(self.compare(fast)[0] / self.compare(ref)[0], 0.8)

    def test_square_scaling_fails(self):
        ref, fast = fixture(30), fixture(45, above_entry=4)
        scaled_ratio = fast[-1][1] * (30/45)**2 / ref[-1][1]
        self.assertAlmostEqual(scaled_ratio, 1.1388888889)
        self.assertAlmostEqual(self.compare(fast)[0], self.compare(ref)[0])

    def test_both_crossings_between_samples(self):
        d, matched = self.compare([(10, 0), (5, 7.5), (0, 10)])
        self.assertFalse(matched)
        self.assertAlmostEqual(d, 6.9084444444)

    def test_exclusions(self):
        for points in [[], fixture(25.56), fixture(30)[:-2], [(ENTRY, 0), (0, -1)],
                       [(ENTRY, 0), (float("nan"), 3), (0, 7)],
                       [(ENTRY, 0), (3, 4), (4, 5), (0, 7)],
                       [(ENTRY, 0), (3, 4), (0, 2)]]:
            with self.subTest(points=points), self.assertRaises(ValueError):
                self.compare(points)
        for valid, brake in [(False, "service"), (True, "handbrake")]:
            with self.assertRaises(ValueError):
                summarize(fixture(30), valid=valid, brake=brake)


def compare_runs(folders):
    import csv
    from pathlib import Path
    if len(folders)<2 or len({Path(f).resolve() for f in folders}) != len(folders):
        raise ValueError("use at least two distinct player runs")
    # Forward velocity includes a small pitch projection. Avoid extrapolating back to 30.
    for mode,label in enumerate(("Native (separate)","NWH asphalt","NWH snow","NWH ice")):
        values=[]
        for folder in folders:
            files=list(Path(folder).glob(f"brake-*-{mode}.csv"))
            if len(files)!=1: raise ValueError("expected one completed stop per mode in "+str(folder))
            with files[0].open(encoding="utf-8-sig",newline="") as stream:
                points=[(float(r["forward_m_s"]),float(r["path_m"])) for r in csv.DictReader(stream)]
            if not points or abs(points[0][0]*3.6-30)>.001:
                raise ValueError("unmatched measured brake entry")
            d,_=summarize(points,valid=True,brake="service",start=29.99/3.6)
            values.append(d)
            print(f"{label} | {files[0].parent.name} | entry {points[0][0]*3.6:.6f} km/h | 29.99 to 2.16 km/h {d:.4f} m")
        if max(values)-min(values)>.01: raise ValueError("repeat spread exceeds 1 cm")


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--test", action="store_true")
    parser.add_argument("--runs", nargs="+", help="two or more clean DeckCheck output folders")
    args=parser.parse_args()
    if args.test:
        unittest.main(argv=["grip_check"], verbosity=2)
    elif args.runs:
        compare_runs(args.runs)
    else:
        demo()

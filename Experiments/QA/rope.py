"""Offline host replay. Run python -B rope.py. No files, sockets or Unity required."""
from dataclasses import dataclass
from struct import Struct
from sys import exit

INPUT = Struct("<iiBff")
TAG = 0x50474901
MODES = ("snapshot", "ordered", "fenced")


def force(span, speed):
    """Signed endpoint forces along the rope in N. Fixed 3.12 m rest length."""
    extension = max(0, span - 3.12)
    damping = 24 * speed * min(1, extension / .12)
    tension = min(190, max(0, 146 * extension + damping))
    return tension, -tension


@dataclass(frozen=True)
class Poll:
    ms: int
    wire: str = ""  # H held, U released, [ first 16 bytes of U, ] its tail
    host: bool = True
    reset: bool = False
    span: float = 3.24
    speed: float = 1.0
    epoch: int = 0  # Synthetic sender metadata outside the 17 bytes.


def replay(mode, polls):
    held = remote = ended = wait_for_up = False
    last = received = epoch = sent = 0
    partial = tail = b""
    peak = 0
    for p in polls:
        events = []
        # At most eight receives per poll. A partial read ends that poll.
        batch = b""
        for symbol in p.wire:
            if symbol == "]":
                batch += tail
                tail = b""
                continue
            sent += 1
            frame = INPUT.pack(TAG, sent, int(symbol == "H"), 0, 0)
            if symbol == "[":
                frame, tail = frame[:16], frame[16:]
            batch += frame
        partial += batch
        ordered = mode != "snapshot"
        fenced = mode == "fenced"
        release = False
        # Proposed guard checks the gap before queued input can refresh last.
        if fenced and remote and p.ms - last > 330:
            events.append("expire")
            epoch += 1
            remote = False
            wait_for_up = True
        for _ in range(8):
            if ended or len(partial) < INPUT.size:
                break
            tag, seq, flags, x, z = INPUT.unpack_from(partial)
            partial = partial[INPUT.size:]
            received += 1
            if tag != TAG or seq != received or flags > 15 or not x*x + z*z <= 1.001:
                raise ValueError("Invalid fixture input")
            last = p.ms
            down = bool(flags & 1)
            events.append(f"{seq}{'H' if down else 'U'}")
            if fenced and p.epoch != epoch:
                events.append("ignore-old")
                continue
            if wait_for_up:
                if down:
                    events.append("wait-for-up")
                    continue
                wait_for_up = False
            release |= remote and not down
            remote = down

        # The draft checks strict thresholds AFTER complete reads.
        age = p.ms - last
        if age > 5000 and not ended:
            ended = True
            events.append("end")
        if not fenced and age > 330 and remote:
            remote = False
            events.append("expire")
        if p.reset:
            events.append("reset")
            peak = 0
            epoch += 1
            if fenced:
                remote = False
                wait_for_up = True

        # One host decision followed by one force sample. Contact is prequalified.
        stop = ended or p.reset or not p.host or not remote or (ordered and release)
        if held and stop:
            events.append("drop")
            held = False
        if not held and not stop:
            events.append("catch")
            held = True
        a, b = force(p.span, p.speed) if held else (0, 0)
        peak = max(peak, a)
        events.append("force")
        yield a, b, peak, events


# Independent fixed expectations per poll. A positive number means one live grip.
# A zero means no grip. Test attached slack separately below.
start = Poll(0, "H")
pull = 41.52
cases = {
    "immediate": ([start, Poll(20, "U"), Poll(40, "H")], [pull, 0, pull]),
    "host drops": ([start, Poll(20, host=False), Poll(40, host=False)], [pull, 0, 0]),
    "split release": ([start, Poll(20, "["), Poll(200, span=4.32, speed=6),
                       Poll(330, span=5.1, speed=6), Poll(331, span=5.106, speed=6),
                       Poll(350, "]")], [pull, pull, 190, 190, 0, 0]),
    "release at 330": ([start, Poll(330, "U")], [pull, 0]),
    "late refresh": ([start, Poll(330), Poll(331, "H"), Poll(350, "U")],
                     [pull, pull, 0, 0]),
    "queued U H": ([start, Poll(100), Poll(200, "UH"), Poll(220, "H")],
                   [pull, pull, 0, pull]),
    "last of eight": ([start, Poll(200, "HHHHHHHUH"), Poll(220)], [pull, 0, pull]),
    "expired backlog": ([start, Poll(331), Poll(350, "UH"), Poll(370, "H"), Poll(380, "H", epoch=1),
                         Poll(390, "U", epoch=1), Poll(410, "H", epoch=1)],
                        [pull, 0, 0, 0, 0, 0, pull]),
    "reset mid-frame": ([start, Poll(50, "["), Poll(80, reset=True), Poll(100),
                         Poll(120, "]H"), Poll(140, "H"), Poll(150, "H", epoch=1),
                         Poll(160, "U", epoch=1), Poll(180, "H", epoch=1)],
                        [pull, pull, 0, 0, 0, 0, 0, 0, pull]),
    "disconnect": ([start, Poll(330), Poll(331), Poll(5000), Poll(5001),
                    Poll(5020, "H", epoch=1)], [pull, pull, 0, 0, 0, 0]),
}

# Pin the exact excess force samples. Derive subsequent transition errors separately.
known = {
    "snapshot": {"late refresh": [331], "queued U H": [200], "expired backlog": [350, 370, 380],
                 "reset mid-frame": [100, 120, 140, 150]},
    "ordered": {"late refresh": [331], "expired backlog": [350, 370, 380],
                "reset mid-frame": [100, 140, 150]},
    "fenced": {},
}


def check(row, want, previous, peak, p):
    a, b, observed_peak, events = row
    peak = max(0 if p.reset else peak, want)
    transitions = [e for e in events if e in ("catch", "drop")]
    desired = [] if bool(previous) == bool(want) else ["catch" if want else "drop"]
    ok = (abs(a - want) < 1e-8 and a == -b and 0 <= a <= 190
          and abs(observed_peak - peak) < 1e-8 and events[-1] == "force"
          and transitions == desired and ("end" in events) == (p.ms == 5001))
    return ok, peak


def main():
    errors = []
    # Span, separating speed, expected tension. Include clamping and damping ramp.
    for span, speed, target in [(3, 4, 0), (3.12, 4, 0), (3.18, 1, 20.76),
                                (3.24, 1, pull), (3.24, -1, 0), (5, 3, 190)]:
        a, b = force(span, speed)
        if abs(a - target) > 1e-8 or a != -b:
            errors.append(("force", span, speed, a, b))
    print("mode case ms expected_N P1_N P2_N peak_N events result")
    for mode in MODES:
        failed = excess = 0
        for name, (polls, expected) in cases.items():
            previous = peak = pinned_previous = pinned_peak = 0
            for p, want, row in zip(polls, expected, replay(mode, polls), strict=True):
                a, b, observed_peak, events = row
                ok, peak = check(row, want, previous, peak, p)
                previous = want
                pinned = pull if p.ms in known[mode].get(name, []) else want
                matches, pinned_peak = check(row, pinned, pinned_previous, pinned_peak, p)
                pinned_previous = pinned
                if not matches:
                    errors.append((mode, name, p.ms, "expected", pinned, "got", row))
                failed += not ok
                excess += a > want + 1e-8
                print(mode, name.replace(" ", "_"), p.ms, f"{want:.2f}", f"{a:.2f}",
                      f"{b:.2f}", f"{observed_peak:.2f}", ",".join(events), "ok" if ok else "FAIL")
        print(mode, failed, "failed polls including", excess, "with excess force")
    if errors:
        print("REGRESSION", errors)
        return 1
    print("PASS: 6 force checks and all three failure patterns reproduced.")
    return 0


if __name__ == "__main__":
    exit(main())

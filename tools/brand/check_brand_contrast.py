"""Check selected brand foreground/background pairs against WCAG thresholds."""

from __future__ import annotations


def linearize(channel: int) -> float:
    value = channel / 255.0
    if value <= 0.04045:
        return value / 12.92
    return ((value + 0.055) / 1.055) ** 2.4


def luminance(color: str) -> float:
    raw = color.removeprefix("#")
    if len(raw) != 6:
        raise ValueError(f"Expected #RRGGBB, got {color!r}")
    red = int(raw[0:2], 16)
    green = int(raw[2:4], 16)
    blue = int(raw[4:6], 16)
    return (
        0.2126 * linearize(red) + 0.7152 * linearize(green) + 0.0722 * linearize(blue)
    )


def contrast_ratio(foreground: str, background: str) -> float:
    lighter, darker = sorted(
        (luminance(foreground), luminance(background)), reverse=True
    )
    return (lighter + 0.05) / (darker + 0.05)


CHECKS = [
    ("ArenaStrike primary text", "#FFFFFF", "#131313", 4.5),
    ("ArenaStrike secondary text", "#D8D8D8", "#131313", 4.5),
    ("ArenaStrike amber A text", "#E39A1B", "#131313", 4.5),
    ("ArenaStrike amber B text", "#D99A1F", "#131313", 4.5),
    ("ArenaStrike primary text on plum surface", "#FFFFFF", "#26212F", 4.5),
    ("ArenaStrike amber A on plum surface", "#E39A1B", "#26212F", 4.5),
    ("ArenaStrike critical text", "#E25555", "#131313", 4.5),
    ("ArenaStrike text on critical surface", "#131313", "#E25555", 4.5),
    ("CostOfStaying primary text", "#F1EBDD", "#171717", 4.5),
    ("CostOfStaying secondary text", "#B9A58A", "#171717", 4.5),
    ("CostOfStaying amber A text", "#E39A1B", "#171717", 4.5),
    ("CostOfStaying amber B text", "#D99A1F", "#171717", 4.5),
    ("CostOfStaying primary text on plum surface", "#FFFFFF", "#251A29", 4.5),
    ("CostOfStaying text on critical surface", "#FFFFFF", "#8A4650", 4.5),
    ("QARAR charcoal on amber A fill", "#1A1A1A", "#E39A1B", 4.5),
    ("QARAR charcoal on amber B fill", "#1A1A1A", "#D99A1F", 4.5),
    ("QARAR white on charcoal", "#FFFFFF", "#1A1A1A", 4.5),
]


def main() -> int:
    failures = 0
    for label, foreground, background, minimum in CHECKS:
        actual = contrast_ratio(foreground, background)
        passed = actual >= minimum
        status = "PASS" if passed else "FAIL"
        print(f"{status} | {label} | {actual:.2f}:1 (minimum {minimum:.1f}:1)")
        failures += not passed
    passed_count = len(CHECKS) - failures
    print(f"SUMMARY | {passed_count}/{len(CHECKS)} contrast checks passed")
    return 1 if failures else 0


if __name__ == "__main__":
    raise SystemExit(main())

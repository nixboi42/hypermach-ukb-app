# UKB serial protocol

This document describes the interoperability contract implemented by the desktop application. All multi-byte floating-point values are IEEE-754 binary32 in big-endian order. Checksums are unsigned additive sums modulo 256 and exclude the checksum byte and trailing CR/LF.

## Serial link

- 115200 baud
- 8 data bits, no parity, one stop bit
- No flow control
- Binary byte stream

## Host mode commands

Mode commands are five bytes: a two-byte command, the modulo-256 sum of those bytes, then `0D 0A`.

| Command | Bytes |
|---|---|
| Start SIT | `AA 20 CA 0D 0A` |
| Start SUT | `AA 22 CC 0D 0A` |
| Stop | `AA 24 CE 0D 0A` |

## SIT telemetry

SIT telemetry is a 36-byte frame.

| Offset | Size | Meaning |
|---:|---:|---|
| 0 | 1 | Header `AB` |
| 1 | 4 | Barometric altitude, metres |
| 5 | 4 | Filtered pressure, hPa |
| 9 | 4 | Acceleration X, g |
| 13 | 4 | Acceleration Y, g |
| 17 | 4 | Acceleration Z, g |
| 21 | 4 | Angular-rate X, degrees/s |
| 25 | 4 | Angular-rate Y, degrees/s |
| 29 | 4 | Angular-rate Z, degrees/s |
| 33 | 1 | Checksum of offsets 0-32 |
| 34 | 1 | `0D` |
| 35 | 1 | `0A` |

## SUT scenario input

The SUT scenario frame uses the same 36-byte shape as SIT telemetry: altitude, pressure, acceleration X/Y/Z, and angle X/Y/Z fields, followed by checksum and CR/LF.

## SUT status output

SUT status is a six-byte frame.

| Offset | Size | Meaning |
|---:|---:|---|
| 0 | 1 | Header `AA` |
| 1 | 1 | Packed state flags |
| 2 | 1 | Reserved (`00`) |
| 3 | 1 | Checksum of offsets 0-2 |
| 4 | 1 | `0D` |
| 5 | 1 | `0A` |

The packed-state byte uses these masks: launched `01`, burnout `02`, altitude threshold 400 m `04`, body-angle error `08`, apogee `10`, drogue fired `20`, descent below 600 m `40`, and main fired `80`.

Hardware and firmware revisions can differ. Validate the exact connected revision before enabling live or energetic testing.

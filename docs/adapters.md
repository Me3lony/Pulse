# Adding a device

1. Check Diagnostics first. If a standard adapter already works, contribute a verification record with the exact model, VID/PID, transport, OS build, firmware and comparison method. Keep USB paths and Bluetooth addresses private.
2. Establish the public specification and license for each additional field. Match VID, PID, collection, report ID and firmware constraints before parsing. Never probe arbitrary vendor commands. No output reports, writes, configuration, pairing or firmware changes in this alpha.
3. Put deterministic parsing in Core. Check lengths, null flags, endianness and ranges. Return null for unknown charge. Do not equate receiver power, cable presence or a coarse battery category with a percentage.
4. Implement IAdapter in App and register it in Widget.sources. Return a List of Reading from Scan. Derive a stable local key with Reading.Key. For a multi-slot receiver include a stable slot discriminator. Release all handles and return a closed Reason value for failures.
5. Keep names and model strings local. Do not add them to Dashboard.Report. Extend shared source labels and both languages if needed.
6. Add isolated fixtures to Tests covering absent, truncated, out-of-range, low, full, charging, disconnected and reconnect cases. Run the tests and the WPF smoke mode. Document the adapter as Experimental.
7. For Verified, compare at two distinct battery levels with a trusted display. Record sleep, wake, unplug, reconnect and charging where applicable. Request review with sanitized evidence and update the matrix for that exact combination.

namespace CakeTools;

internal sealed record HardwareParts(string MachineGuid, string SystemVolumeSerial, string CpuSignature, string BiosUuid, string MachineGuidSource, string SystemVolumeSource, string CpuSource, string BiosSource)
{
	public override string ToString()
	{
		return $"guid={Truncate(MachineGuid)} vol={SystemVolumeSerial} cpu={Truncate(CpuSignature)} bios={Truncate(BiosUuid)} ({MachineGuidSource}/{SystemVolumeSource}/{CpuSource}/{BiosSource})";
	}

	private static string Truncate(string value)
	{
		if (value.Length > 24)
		{
			return value.Substring(0, 24) + "…";
		}
		return value;
	}
}

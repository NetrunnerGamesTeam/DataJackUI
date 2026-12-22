namespace DataJackUIGui.Services;

public readonly record struct DepotCacheMigrationResult(int Moved, int AlreadyPresent, int Rejected, int Failed)
{
	public bool IsEmpty
	{
		get
		{
			if (Moved == 0 && AlreadyPresent == 0 && Rejected == 0)
			{
				return Failed == 0;
			}
			return false;
		}
	}
}

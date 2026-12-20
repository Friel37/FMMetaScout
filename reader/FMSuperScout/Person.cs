using System.Collections.Generic;

namespace FMSuperScout;

internal sealed class Person
{
	public uint Uid;

	public string Name;

	public int Age;

	public int BirthYear;

	public int BirthDoy;

	public List<string> Nat;

	public uint NatId;

	public int JobId;

	public string Club;

	public string OwnerClub;

	public string Div;

	public int Gender;

	public int TeamType = -1;

	public bool IsPlayer;

	public ushort Ca;

	public ushort Pa;

	public int Height;

	public string Foot;

	public List<string> PosArr;

	public long Value = -1L;

	public long GuideValue = -1L;

	public long Wage = -1L;

	public string Expires;

	public bool Listed;

	public bool LoanListed;

	public byte StatusFlags;

	public bool NotForSale;

	public bool SetForRelease;

	public int CurRep;

	public int WorldRep;

	public int ClubRep;

	public int Ambition;

	public int Loyalty;

	public int Professionalism;

	public int Adaptability;

	public int Pressure;

	public int Sportsmanship;

	public int Temperament;

	public int Controversy;

	public ulong PersonAddr;

	public ulong PlAddr;

	public string Job;

	// Attribuutwaarden in de vaste volgorde van Dumper.PlayerAttrTable / StaffAttrTable
	// (0..20). Voorheen was dit een Dictionary<string,int> per persoon; dat kostte ~485 MB
	// aan allocaties en GC tijdens een scan.
	public byte[] Attrs;

	public byte[] StaffAttrs;
}

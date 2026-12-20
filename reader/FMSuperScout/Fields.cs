namespace FMSuperScout;

internal static class Fields
{
	public const int SUPPORTED_MAJOR = 27;

	public const int SUPPORTED_MINOR = 0;

	public const string SUPPORTED_VERSION = "27.2.1+2536568";

	public const string SUPPORTED_STEAM_BUILD = "27314995";

	public const int OBJ_DUNI = 12;

	public const int PLAYER_OFFSET = 648;

	public const int PLAYER_STAFF_OFFSET = 896;

	public const int STAFF_OFFSET = 256;

	public const int HUMAN_MANAGER_OFFSET = 1088;

	public const int PLAO_CA = 612;

	public const int PLAO_PA = 614;

	public const int PLAO_HOME_REP = 606;

	public const int PLAO_CUR_REP = 608;

	public const int PLAO_WORLD_REP = 610;

	public const int PLAO_CONDITION = 600;

	public const int PLAO_MORALE = 620;

	public const int PLAO_HEIGHT = 558;

	public const int PLAO_POSITIONS = 336;

	public const int PLAO_ATTRS = 351;

	public const int PLAO_GUIDE_VALUE = 564;

	public const int PLAO_TRANSFER_VALUE = 568;

	public const int PERO_GENDER = 25;

	public const int GENDER_FEMALE_BIT = 16;

	public const int PERO_FIRST_NAME = 80;

	public const int PERO_SECOND_NAME = 88;

	public const int PERO_COMMON_NAME = 96;

	public const int PERO_NATION = 104;

	public const int PERO_DOB = 136;

	public const int PERO_FULL_CONTRACT = 168;

	public const int PERO_ADAPTABILITY = 112;

	public const int PERO_AMBITION = 113;

	public const int PERO_LOYALTY = 114;

	public const int PERO_PRESSURE = 115;

	public const int PERO_PROFESSIONALISM = 116;

	public const int PERO_SPORTSMANSHIP = 117;

	public const int PERO_TEMPERAMENT = 118;

	public const int PERO_CONTROVERSY = 119;

	public const int CON_WEEKLY_WAGE = 32;

	public const int CON_EXPIRY = 72;

	public const int CON_SQUAD_NUMBER = 93;

	public const int CON_STATUS_FLAGS = 87;

	public const int NATION_SHORT_NAME = 32;

	public const int NATION_NAME = 48;

	public const int TEAM_COMP = 80;

	public const int TEAM_COMP_ALT = 96;

	public const int COMP_NAME = 64;

	public const int COMP_SHORT_NAME = 72;

	public const int TEAM_SCHEDULE = 160;

	public const int SCHED_NEXT_MATCH = 148;

	public const int SCHED_NEXT_MATCH_ALT = 24;

	public const int NPLO_CA = 218;

	public const int NPLO_PA = 220;

	public const int NPLO_HOME_REP = 212;

	public const int NPLO_CUR_REP = 214;

	public const int NPLO_WORLD_REP = 216;

	public const int NPLO_ATTRS = 16;

	public static readonly (string key, int off)[] PlayerAttrs = new (string, int)[47]
	{
		("Crossing", 0),
		("Dribbling", 1),
		("Finishing", 2),
		("Heading", 3),
		("LongShots", 4),
		("Marking", 5),
		("OffTheBall", 6),
		("Passing", 7),
		("PenaltyTaking", 8),
		("Tackling", 9),
		("Vision", 10),
		("Handling", 11),
		("AerialReach", 12),
		("CommandOfArea", 13),
		("Communication", 14),
		("Kicking", 15),
		("Throwing", 16),
		("Anticipation", 17),
		("Decisions", 18),
		("OneOnOnes", 19),
		("Positioning", 20),
		("Reflexes", 21),
		("FirstTouch", 22),
		("Technique", 23),
		("Flair", 26),
		("Corners", 27),
		("Teamwork", 28),
		("WorkRate", 29),
		("LongThrows", 30),
		("Eccentricity", 31),
		("RushingOut", 32),
		("Punching", 33),
		("Acceleration", 34),
		("FreeKicks", 35),
		("Strength", 36),
		("Stamina", 37),
		("Pace", 38),
		("JumpingReach", 39),
		("Leadership", 40),
		("Balance", 42),
		("Bravery", 43),
		("Aggression", 45),
		("Agility", 46),
		("NaturalFitness", 50),
		("Determination", 51),
		("Composure", 52),
		("Concentration", 53)
	};

	public static readonly (string key, int off)[] PlayerHiddenAttrs = new (string, int)[5]
	{
		("Dirtiness", 41),
		("Consistency", 44),
		("ImportantMatches", 47),
		("InjuryProneness", 48),
		("Versatility", 49)
	};

	public const int FOOT_LEFT = 24;

	public const int FOOT_RIGHT = 25;

	public static readonly (string key, int off)[] Positions = new (string, int)[15]
	{
		("GK", 0),
		("SW", 1),
		("DL", 2),
		("DC", 3),
		("DR", 4),
		("DM", 5),
		("ML", 6),
		("MC", 7),
		("MR", 8),
		("AML", 9),
		("AMC", 10),
		("AMR", 11),
		("ST", 12),
		("WBL", 13),
		("WBR", 14)
	};

	public static readonly (string key, int off)[] StaffAttrs = new (string, int)[21]
	{
		("Aanvallen", 34),
		("Verdedigen", 35),
		("Fitheid", 36),
		("Balbezit", 37),
		("Technisch", 38),
		("Tactisch", 39),
		("Standaardsituaties", 51),
		("Vastberadenheid", 13),
		("Man-management", 30),
		("Motiveren", 31),
		("Oordeel_vermogen", 28),
		("Oordeel_potentie", 29),
		("Oordeel_staf", 50),
		("Onderhandelen", 49),
		("Tactische_kennis", 33),
		("Fysiotherapie", 32),
		("Sportwetenschap", 47),
		("Data_analyse", 44),
		("Jeugd", 12),
		("KV_reflexen", 27),
		("Authority", 4)
	};
}

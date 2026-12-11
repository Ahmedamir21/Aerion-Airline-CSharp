namespace Aerion.Data;

public class SeatRow
{
    public int Number { get; set; }
    public List<List<string>> Groups { get; set; } = new();
}

public class Cabin
{
    public string Name { get; set; } = "";
    public List<SeatRow> Rows { get; set; } = new();
}

public class SeatConfig
{
    public int[] BusinessGroups { get; set; } = new int[0];
    public int[] EconomyGroups { get; set; } = new int[0];
    public int BusinessRows { get; set; }
}

public class SeatInfo
{
    public string Number { get; set; } = "";
    public string ClassName { get; set; } = "";
}

// The aircraft only stores its seat count, so the cabin shape is derived from it:
// small planes 3-3, A330 size 2-4-2, the biggest 3-4-3. Front rows are business.
public static class SeatLayout
{
    private const string Letters = "ABCDEFGHJK";

    public static SeatConfig Config(int total)
    {
        SeatConfig config = new SeatConfig();
        if (total >= 340)
        {
            config.BusinessGroups = new[] { 1, 2, 1 };
            config.EconomyGroups = new[] { 3, 4, 3 };
            config.BusinessRows = 6;
        }
        else if (total >= 280)
        {
            config.BusinessGroups = new[] { 1, 2, 1 };
            config.EconomyGroups = new[] { 2, 4, 2 };
            config.BusinessRows = 6;
        }
        else if (total >= 200)
        {
            config.BusinessGroups = new[] { 2, 2 };
            config.EconomyGroups = new[] { 3, 3 };
            config.BusinessRows = 3;
        }
        else
        {
            config.BusinessGroups = new[] { 2, 2 };
            config.EconomyGroups = new[] { 3, 3 };
            config.BusinessRows = 2;
        }
        return config;
    }

    private static int Total(int[] values)
    {
        int total = 0;
        foreach (int value in values) total += value;
        return total;
    }

    public static List<Cabin> Build(int total, out List<int> exitRows)
    {
        SeatConfig config = Config(total);
        int bizWidth = Total(config.BusinessGroups);
        int ecoWidth = Total(config.EconomyGroups);
        int bizTotal = Math.Min(config.BusinessRows * bizWidth, total);
        int ecoTotal = total - bizTotal;

        List<Cabin> cabins = new List<Cabin>();
        int rowNo = 1;
        rowNo = AddCabin(cabins, "Business", config.BusinessGroups, bizWidth, bizTotal, rowNo);
        rowNo = AddCabin(cabins, "Economy", config.EconomyGroups, ecoWidth, ecoTotal, rowNo);

        exitRows = new List<int>();
        List<SeatRow> eco = cabins[1].Rows;
        if (eco.Count > 12)
        {
            exitRows.Add(eco[8].Number);
            exitRows.Add(eco[9].Number);
        }
        return cabins;
    }

    private static int AddCabin(List<Cabin> cabins, string name, int[] groups, int width, int count, int rowNo)
    {
        Cabin cabin = new Cabin();
        cabin.Name = name;
        int left = count;
        int rowCount = (int)Math.Ceiling(count / (double)width);
        for (int i = 0; i < rowCount; i++)
        {
            int n = Math.Min(width, left);
            left -= n;
            SeatRow row = new SeatRow();
            row.Number = rowNo;
            int pos = 0;
            foreach (int g in groups)
            {
                List<string> group = new List<string>();
                for (int k = 0; k < g && pos < n; k++, pos++)
                {
                    group.Add(rowNo.ToString() + Letters[pos]);
                }
                if (group.Count > 0) row.Groups.Add(group);
            }
            cabin.Rows.Add(row);
            rowNo++;
        }
        cabins.Add(cabin);
        return rowNo;
    }

    // Flat list used when a flight is created: seat number and the name of its fare class.
    public static List<SeatInfo> SeatList(int total)
    {
        List<SeatInfo> list = new List<SeatInfo>();
        List<int> exitRows;
        List<Cabin> cabins = Build(total, out exitRows);
        foreach (Cabin cabin in cabins)
        {
            foreach (SeatRow row in cabin.Rows)
            {
                foreach (List<string> group in row.Groups)
                {
                    foreach (string number in group)
                    {
                        SeatInfo info = new SeatInfo();
                        info.Number = number;
                        info.ClassName = cabin.Name;
                        list.Add(info);
                    }
                }
            }
        }
        return list;
    }
}

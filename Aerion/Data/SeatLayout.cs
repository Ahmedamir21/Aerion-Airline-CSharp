namespace Aerion.Data;

// One physical row of seats, grouped by aisle spacing.
public class SeatRow
{
    public int Number { get; set; }
    public List<List<string>> Groups { get; set; } = new();
}

// One cabin section (Business or Economy) with its rows.
public class Cabin
{
    public string Name { get; set; } = "";
    public List<SeatRow> Rows { get; set; } = new();
}

// The seat layout pattern chosen for an aircraft size.
public class SeatConfig
{
    public int[] BusinessGroups { get; set; } = new int[0];
    public int[] EconomyGroups { get; set; } = new int[0];
    public int BusinessRows { get; set; }
}

// A single seat: its number (e.g. 12A) and its cabin class name.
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

    // Picks the row pattern and business-row count for a given seat total.
    public static SeatConfig Config(int total)
    {
        SeatConfig config = new SeatConfig();
        // The largest aircraft uses 1-2-1 business and 3-4-3 economy.
        if (total >= 340)
        {
            config.BusinessGroups = new[] { 1, 2, 1 };
            config.EconomyGroups = new[] { 3, 4, 3 };
            config.BusinessRows = 6;
        }
        // A330-size aircraft uses 1-2-1 business and 2-4-2 economy.
        else if (total >= 280)
        {
            config.BusinessGroups = new[] { 1, 2, 1 };
            config.EconomyGroups = new[] { 2, 4, 2 };
            config.BusinessRows = 6;
        }
        // Medium aircraft use 2-2 business and 3-3 economy with three business rows.
        else if (total >= 200)
        {
            config.BusinessGroups = new[] { 2, 2 };
            config.EconomyGroups = new[] { 3, 3 };
            config.BusinessRows = 3;
        }
        // Small aircraft use 2-2 business and 3-3 economy with two business rows.
        else
        {
            config.BusinessGroups = new[] { 2, 2 };
            config.EconomyGroups = new[] { 3, 3 };
            config.BusinessRows = 2;
        }
        return config;
    }

    // Adds up all seat groups in one row pattern.
    private static int Total(int[] values)
    {
        int total = 0;
        // Sum each group size to get the row width.
        foreach (int value in values) total += value;
        return total;
    }

    // Builds both cabins and returns the aircraft exit-row numbers.
    public static List<Cabin> Build(int total, out List<int> exitRows)
    {
        SeatConfig config = Config(total);
        int bizWidth = Total(config.BusinessGroups);
        int ecoWidth = Total(config.EconomyGroups);
        int bizTotal = Math.Min(config.BusinessRows * bizWidth, total);
        int ecoTotal = total - bizTotal;

        // Fill the business cabin first, then economy with the remaining seats.
        List<Cabin> cabins = new List<Cabin>();
        int rowNo = 1;
        rowNo = AddCabin(cabins, "Business", config.BusinessGroups, bizWidth, bizTotal, rowNo);
        rowNo = AddCabin(cabins, "Economy", config.EconomyGroups, ecoWidth, ecoTotal, rowNo);

        // Place exit rows at the middle of a long economy cabin.
        exitRows = new List<int>();
        List<SeatRow> eco = cabins[1].Rows;
        if (eco.Count > 12)
        {
            exitRows.Add(eco[8].Number);
            exitRows.Add(eco[9].Number);
        }
        return cabins;
    }

    // Creates one cabin's rows and returns the next free row number.
    private static int AddCabin(List<Cabin> cabins, string name, int[] groups, int width, int count, int rowNo)
    {
        Cabin cabin = new Cabin();
        cabin.Name = name;
        int left = count;
        int rowCount = (int)Math.Ceiling(count / (double)width);
        // Build each row, filling seat letters group by group.
        for (int i = 0; i < rowCount; i++)
        {
            int n = Math.Min(width, left);
            left -= n;
            SeatRow row = new SeatRow();
            row.Number = rowNo;
            int pos = 0;
            // Fill each group, stopping when the row is full.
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
        // Walk every cabin, row and group to flatten all seats into one list.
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

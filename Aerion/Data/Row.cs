using System.Data;

namespace Aerion.Data;

// Small helpers to read one column from a row of a DataTable.
public static class Row
{
    public static string Str(DataRow row, string column)
    {
        object value = row[column];
        if (value == DBNull.Value) return "";
        return Convert.ToString(value) ?? "";
    }

    public static string? NStr(DataRow row, string column)
    {
        object value = row[column];
        if (value == DBNull.Value) return null;
        return Convert.ToString(value);
    }

    public static int Int(DataRow row, string column)
    {
        object value = row[column];
        if (value == DBNull.Value) return 0;
        return Convert.ToInt32(value);
    }

    public static int? NInt(DataRow row, string column)
    {
        object value = row[column];
        if (value == DBNull.Value) return null;
        return Convert.ToInt32(value);
    }

    public static decimal Dec(DataRow row, string column)
    {
        object value = row[column];
        if (value == DBNull.Value) return 0m;
        return Convert.ToDecimal(value);
    }

    public static DateTime Date(DataRow row, string column)
    {
        return Convert.ToDateTime(row[column]);
    }

    public static DateTime? NDate(DataRow row, string column)
    {
        object value = row[column];
        if (value == DBNull.Value) return null;
        return Convert.ToDateTime(value);
    }
}

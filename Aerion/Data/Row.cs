using System.Data;

namespace Aerion.Data;

// Small helpers to read one column from a row of a DataTable.
public static class Row
{
    // Reads a column as text, turning NULL into an empty string.
    public static string Str(DataRow row, string column)
    {
        object value = row[column];
        // Return an empty string when the column is NULL.
        if (value == DBNull.Value) return "";
        return Convert.ToString(value) ?? "";
    }

    // Reads a column as nullable text, keeping NULL as null.
    public static string? NStr(DataRow row, string column)
    {
        object value = row[column];
        // Return null when the column is NULL.
        if (value == DBNull.Value) return null;
        return Convert.ToString(value);
    }

    // Reads a column as an int, turning NULL into zero.
    public static int Int(DataRow row, string column)
    {
        object value = row[column];
        // Return zero when the column is NULL.
        if (value == DBNull.Value) return 0;
        return Convert.ToInt32(value);
    }

    // Reads a column as a nullable int, keeping NULL as null.
    public static int? NInt(DataRow row, string column)
    {
        object value = row[column];
        // Return null when the column is NULL.
        if (value == DBNull.Value) return null;
        return Convert.ToInt32(value);
    }

    // Reads a column as a decimal, turning NULL into zero.
    public static decimal Dec(DataRow row, string column)
    {
        object value = row[column];
        // Return zero when the column is NULL.
        if (value == DBNull.Value) return 0m;
        return Convert.ToDecimal(value);
    }

    // Reads a column as a date and time.
    public static DateTime Date(DataRow row, string column)
    {
        return Convert.ToDateTime(row[column]);
    }

    // Reads a column as a nullable date and time.
    public static DateTime? NDate(DataRow row, string column)
    {
        object value = row[column];
        // Return null when the column is NULL.
        if (value == DBNull.Value) return null;
        return Convert.ToDateTime(value);
    }
}

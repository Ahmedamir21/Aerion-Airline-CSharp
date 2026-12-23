using System.Data;
using Microsoft.Data.SqlClient;

namespace Aerion.Data;

// All database access goes through this class (ADO.NET).
public class Db
{
    private readonly string _cs;

    // Reads the "Aerion" connection string from configuration.
    public Db(IConfiguration config)
    {
        _cs = config.GetConnectionString("Aerion")
              ?? throw new InvalidOperationException("Connection string 'Aerion' is missing");
    }

    // Opens a new connection to the database.
    public SqlConnection Open()
    {
        SqlConnection con = new SqlConnection(_cs);
        con.Open();
        return con;
    }

    // Runs a SELECT and returns all rows in a DataTable.
    public DataTable Select(string sql, Dictionary<string, object?>? parameters = null)
    {
        // Open the connection and build the command with its parameters.
        using (SqlConnection con = Open())
        {
            using (SqlCommand cmd = new SqlCommand(sql, con))
            {
                AddParameters(cmd, parameters);
                // Run the query and load every row into the DataTable.
                using (SqlDataReader reader = cmd.ExecuteReader())
                {
                    DataTable table = new DataTable();
                    table.Load(reader);
                    return table;
                }
            }
        }
    }

    // Runs a query that returns one value (first column of the first row).
    public object? Scalar(string sql, Dictionary<string, object?>? parameters = null)
    {
        // Open the connection, run the command and return its first value.
        using (SqlConnection con = Open())
        {
            using (SqlCommand cmd = new SqlCommand(sql, con))
            {
                AddParameters(cmd, parameters);
                return cmd.ExecuteScalar();
            }
        }
    }

    // Returns a scalar result as an int, or 0 when it is NULL.
    public int Int(string sql, Dictionary<string, object?>? parameters = null)
    {
        object? value = Scalar(sql, parameters);
        // Treat NULL as zero so callers always get a number.
        if (value == null || value == DBNull.Value) return 0;
        return Convert.ToInt32(value);
    }

    // Runs INSERT, UPDATE or DELETE and returns the number of affected rows.
    public int Execute(string sql, Dictionary<string, object?>? parameters = null)
    {
        // Open the connection and run the statement.
        using (SqlConnection con = Open())
        {
            using (SqlCommand cmd = new SqlCommand(sql, con))
            {
                AddParameters(cmd, parameters);
                return cmd.ExecuteNonQuery();
            }
        }
    }

    // Starts a transaction: every statement is saved together, or none of them.
    public DbTransaction BeginTransaction()
    {
        return new DbTransaction(_cs);
    }

    // Adds every entry of the dictionary to the command as a named parameter.
    public static void AddParameters(SqlCommand cmd, Dictionary<string, object?>? parameters)
    {
        // Do nothing when the caller supplied no parameters.
        if (parameters == null) return;
        // Add each value to the command, turning null into DBNull for SQL Server.
        foreach (string name in parameters.Keys)
        {
            object value = parameters[name] ?? DBNull.Value;
            cmd.Parameters.AddWithValue(name, value);
        }
    }
}

// One open connection with a transaction, so several statements can run as one unit.
public class DbTransaction
{
    private readonly SqlConnection _con;
    private readonly SqlTransaction _tran;
    private bool _finished;

    // Opens a connection and starts a SQL transaction on it.
    public DbTransaction(string connectionString)
    {
        _con = new SqlConnection(connectionString);
        _con.Open();
        _tran = _con.BeginTransaction();
    }

    // Runs a SELECT inside the transaction and returns its rows.
    public DataTable Select(string sql, Dictionary<string, object?>? parameters = null)
    {
        // Create the command on the open transaction and load the rows.
        using (SqlCommand cmd = new SqlCommand(sql, _con, _tran))
        {
            Db.AddParameters(cmd, parameters);
            using (SqlDataReader reader = cmd.ExecuteReader())
            {
                DataTable table = new DataTable();
                table.Load(reader);
                return table;
            }
        }
    }

    // Runs a query inside the transaction that returns one value.
    public object? Scalar(string sql, Dictionary<string, object?>? parameters = null)
    {
        // Build the transactional command and return the first value.
        using (SqlCommand cmd = new SqlCommand(sql, _con, _tran))
        {
            Db.AddParameters(cmd, parameters);
            return cmd.ExecuteScalar();
        }
    }

    // Runs INSERT/UPDATE/DELETE inside the transaction and returns affected rows.
    public int Execute(string sql, Dictionary<string, object?>? parameters = null)
    {
        // Build the transactional command and execute it.
        using (SqlCommand cmd = new SqlCommand(sql, _con, _tran))
        {
            Db.AddParameters(cmd, parameters);
            return cmd.ExecuteNonQuery();
        }
    }

    // Saves every statement made in this transaction.
    public void Commit()
    {
        _tran.Commit();
        _finished = true;
    }

    // Undoes every statement made in this transaction (only once).
    public void Rollback()
    {
        // Skip the rollback when the transaction was already finished.
        if (_finished) return;
        _tran.Rollback();
        _finished = true;
    }

    // Releases the transaction and closes the connection.
    public void Close()
    {
        _tran.Dispose();
        _con.Dispose();
    }
}

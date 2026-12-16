using System.Data;
using Microsoft.Data.SqlClient;

namespace Aerion.Data;

// All database access goes through this class (ADO.NET).
public class Db
{
    private readonly string _cs;

    public Db(IConfiguration config)
    {
        _cs = config.GetConnectionString("Aerion")
              ?? throw new InvalidOperationException("Connection string 'Aerion' is missing");
    }

    public SqlConnection Open()
    {
        SqlConnection con = new SqlConnection(_cs);
        con.Open();
        return con;
    }

    // Runs a SELECT and returns all rows in a DataTable.
    public DataTable Select(string sql, Dictionary<string, object?>? parameters = null)
    {
        using (SqlConnection con = Open())
        {
            using (SqlCommand cmd = new SqlCommand(sql, con))
            {
                AddParameters(cmd, parameters);
                using (SqlDataReader reader = cmd.ExecuteReader())
                {
                    DataTable table = new DataTable();
                    table.Load(reader);
                    return table;
                }
            }
        }
    }

    public object? Scalar(string sql, Dictionary<string, object?>? parameters = null)
    {
        using (SqlConnection con = Open())
        {
            using (SqlCommand cmd = new SqlCommand(sql, con))
            {
                AddParameters(cmd, parameters);
                return cmd.ExecuteScalar();
            }
        }
    }

    public int Int(string sql, Dictionary<string, object?>? parameters = null)
    {
        object? value = Scalar(sql, parameters);
        if (value == null || value == DBNull.Value) return 0;
        return Convert.ToInt32(value);
    }

    // Runs INSERT, UPDATE or DELETE and returns the number of affected rows.
    public int Execute(string sql, Dictionary<string, object?>? parameters = null)
    {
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

    public static void AddParameters(SqlCommand cmd, Dictionary<string, object?>? parameters)
    {
        if (parameters == null) return;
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

    public DbTransaction(string connectionString)
    {
        _con = new SqlConnection(connectionString);
        _con.Open();
        _tran = _con.BeginTransaction();
    }

    public DataTable Select(string sql, Dictionary<string, object?>? parameters = null)
    {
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

    public object? Scalar(string sql, Dictionary<string, object?>? parameters = null)
    {
        using (SqlCommand cmd = new SqlCommand(sql, _con, _tran))
        {
            Db.AddParameters(cmd, parameters);
            return cmd.ExecuteScalar();
        }
    }

    public int Execute(string sql, Dictionary<string, object?>? parameters = null)
    {
        using (SqlCommand cmd = new SqlCommand(sql, _con, _tran))
        {
            Db.AddParameters(cmd, parameters);
            return cmd.ExecuteNonQuery();
        }
    }

    public void Commit()
    {
        _tran.Commit();
        _finished = true;
    }

    public void Rollback()
    {
        if (_finished) return;
        _tran.Rollback();
        _finished = true;
    }

    public void Close()
    {
        _tran.Dispose();
        _con.Dispose();
    }
}

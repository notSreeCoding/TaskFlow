using System.Data;
using System.Security.Cryptography;
using System.Text;
using Microsoft.Data.SqlClient;

namespace TaskFlow.BFF.Authentication
{
    public class SqlSessionLock
    {
        private readonly string _connectionString;

        public SqlSessionLock(string connectionString)
        {
            _connectionString = connectionString;
        }

        public async Task<T> ExecuteAsync<T>(
            string sessionKey,
            Func<Task<T>> operation,
            CancellationToken cancellationToken)
        {
            var resource = "TaskFlow.BFF:" +
                Convert.ToHexString(
                    SHA256.HashData(
                        Encoding.UTF8.GetBytes(sessionKey)));

            await using var connection =
                new SqlConnection(_connectionString);

            await connection.OpenAsync(cancellationToken);

            await using var transaction =
                (SqlTransaction)await connection
                    .BeginTransactionAsync(cancellationToken);

            await using var command = new SqlCommand(
                "sys.sp_getapplock",
                connection,
                transaction);

            command.CommandType = CommandType.StoredProcedure;

            command.Parameters.AddWithValue(
                "@Resource", resource);

            command.Parameters.AddWithValue(
                "@LockMode", "Exclusive");

            command.Parameters.AddWithValue(
                "@LockOwner", "Transaction");

            command.Parameters.AddWithValue(
                "@LockTimeout", 10000);

            var returnValue = command.Parameters.Add(
                "@RETURN_VALUE", SqlDbType.Int);

            returnValue.Direction =
                ParameterDirection.ReturnValue;

            await command.ExecuteNonQueryAsync(
                cancellationToken);

            if ((int)returnValue.Value < 0)
            {
                throw new TimeoutException(
                    "Unable to acquire session lock.");
            }

            var result = await operation();

            await transaction.CommitAsync(
                CancellationToken.None);

            return result;
        }
    }
}


using LmsDapper.Models;
using Microsoft.Data.SqlClient;
using RepoDb;
using RepoDb.SqlServer;

namespace LmsDapper;

public static class StudentBulkUpdater
{
    public static void Initialize()
    {
        GlobalConfiguration
            .Setup()
            .UseSqlServer();
    }

    public static int UpdateStudents(
        SqlConnection connection,
        IEnumerable<StudentUpdateRow> updates,
        SqlTransaction transaction) => connection.BulkUpdate(
            "[identity].[StudentProfiles]",
            updates,
            qualifiers: student => student.StudentNumber,
            transaction: transaction
        );
}

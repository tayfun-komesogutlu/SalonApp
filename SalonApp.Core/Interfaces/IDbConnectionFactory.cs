using System.Data;

namespace SalonApp.Core.Interfaces;

public interface IDbConnectionFactory
{
    IDbConnection CreateConnection();
}

using SV22T1020076.DataLayers.Interfaces;
using SV22T1020076.Models.DataDictionary;
using SQLite = SV22T1020076.DataLayers.SQLite;   // Alias cho SQLite

namespace SV22T1020076.BusinessLayers
{
    public static class DictionaryDataService
    {
        private static readonly IDataDictionaryRepository<Province> provinceDB;

        static DictionaryDataService()
        {
            provinceDB = new SQLite.ProvinceRepository(Configuration.ConnectionString);
        }

        public static async Task<List<Province>> ListProvincesAsync()
        {
            return await provinceDB.ListAsync();
        }
    }
}
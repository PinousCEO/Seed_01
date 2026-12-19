using System;
using System.Collections.Generic;
using LiteDB;

namespace SevenBells
{
    // Only real combat spawns enter this collection. The catalog's stable key is the database primary key.
    public sealed class EnemyJournal : IDisposable
    {
        readonly LiteDatabase database;
        readonly ILiteCollection<BsonDocument> entries;
        public EnemyJournal(string path)
        {
#if UNITY_STANDALONE_WIN || UNITY_EDITOR_WIN
            database=new LiteDatabase(new ConnectionString{Filename=path,Connection=ConnectionType.Shared});
#else
            database=new LiteDatabase(path);
#endif
            entries = database.GetCollection("first_encounters");
        }
        public static EnemyJournal Open() => new EnemyJournal(System.IO.Path.Combine(UnityEngine.Application.persistentDataPath,"sevenbells-bestiary.db"));
        public int[] FirstRooms()
        {
            var result=new int[RaidCodex.Species.Length];
            for(int i=0;i<result.Length;i++)
            {
                var record=Entry(i);
                if(record!=null)result[i]=record["room"].AsInt32;
            }
            return result;
        }
        public bool Contains(int species) => entries.Exists(Query.EQ("_id", RaidCodex.Key(species)));
        public List<int> Discover(IEnumerable<int> sightings,int room,int hero)
        {
            var added=new List<int>();
            database.BeginTrans();
            try
            {
                foreach(int species in sightings)
                {
                    if(Contains(species))continue;
                    entries.Insert(new BsonDocument {
                        ["_id"]=RaidCodex.Key(species), ["name"]=RaidCodex.Species[species],
                        ["story"]=RaidCodex.Stories[species], ["ability"]=RaidCodex.Ability(species),
                        ["room"]=room, ["hero"]=BellCodex.Heroes[hero], ["utc"]=DateTime.UtcNow
                    });
                    added.Add(species);
                }
                database.Commit();
                return added;
            }
            catch { database.Rollback(); throw; }
        }
        public BsonDocument Entry(int species) => entries.FindById(RaidCodex.Key(species));
        public void Dispose() => database.Dispose();
    }
}

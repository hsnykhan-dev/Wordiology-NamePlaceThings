using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using UnityEngine;

if (!Application.isPlaying || UnityEngine.SceneManagement.SceneManager.GetActiveScene().name != "Main Menu")
    throw new Exception("Run this check in Play Mode from Main Menu in a QA Editor.");

var database = WordDatabase.Instance;
var checks = new List<string>();
void Require(bool condition, string name)
{
    if (!condition) throw new Exception(name);
    checks.Add(name);
}
string Id(Category category, string input)
{
    if (!database.TryResolveAnswer(category,input,out string id)) throw new Exception($"Unmatched {category}: {input}");
    return id;
}
Require(Id(Category.Place,"Eiffel Tower")==Id(Category.Landmarks,"Tour Eiffel"),"Landmark annotations and aliases");
Require(!database.IsValidWord(Category.Cities,"Eiffel Tower"),"Wrong category is rejected");
Require(!database.IsValidWord(Category.Landmarks,"Eiffel Tower – France"),"A location annotation is not an answer");
Require(Id(Category.Cities,"  NEW   YORK CITY ")==Id(Category.Cities,"NYC"),"New York aliases and spacing");
Require(Id(Category.Cities,"São Paulo")==Id(Category.Cities,"Sao Paulo") &&
    Id(Category.Cities,"São Paulo")==Id(Category.Cities,"Sa\u0303o Paulo"),"Unicode canonical and accent matching");
Require(Id(Category.Countries,"Côte d’Ivoire")==Id(Category.Countries,"Cote d'Ivoire"),"Typographic and ASCII apostrophes");
Require(Id(Category.Countries,"Åland")==Id(Category.Countries,"Aland Islands"),"Territory annotation is not part of the name");
Require(Id(Category.Countries,"Congo-Brazzaville")!=Id(Category.Countries,"DR Congo"),"Distinct countries keep distinct IDs");
Require(database.IsValidWord(Category.Place,"Singapore") && database.IsValidWord(Category.Cities,"Singapore") &&
    database.IsValidWord(Category.Countries,"Singapore"),"Same name valid in multiple place subcategories");
Require(!database.IsValidWord(Category.Cities,"Pariss"),"Typos are not automatically scored");

var familyAliases = new[]
{
    (Category.Person,"JK Rowling","J. K. Rowling"),
    (Category.Place,"New York City","NYC"),
    (Category.Things,"television","TV set"),
    (Category.Food,"aubergine","Brinjal"),
    (Category.AnimalBirds,"Orca","Killer whale"),
    (Category.Entertainment,"Star Wars: A New Hope","A New Hope"),
    (Category.Sports,"table tennis","Ping-Pong"),
    (Category.Brands,"Volkswagen","VW")
};
foreach(var sample in familyAliases)
    Require(Id(sample.Item1,sample.Item2)==Id(sample.Item1,sample.Item3),"Alias in "+sample.Item1);

var sourcedAnswers = new[]
{
    (Category.CommonName, "Zachary", "ssa-name:"),
    (Category.Authors, "Chimamanda Ngozi Adichie", "wikidata:"),
    (Category.Actors, "Michelle Yeoh", "wikidata:"),
    (Category.HistoricalFigures, "Hatshepsut", "wikidata:"),
    (Category.HouseholdItems, "Ramequin", "wordnet3:"),
    (Category.Electronics, "Router", "wordnet3:"),
    (Category.Tools, "Plumb bob", "wordnet3:"),
    (Category.Fruits, "Star fruit", "wordnet3:"),
    (Category.Vegetables, "Celery root", "wordnet3:"),
    (Category.CuisineDishes, "Gumbo", "wordnet3:"),
    (Category.SweetBakery, "Donut", "wordnet3:"),
    (Category.Mammals, "Aardwolf", "wordnet3:"),
    (Category.Birds, "Cassowary", "wordnet3:"),
    (Category.Insects, "Lightning bug", "wordnet3:"),
    (Category.Reptiles, "Cottonmouth", "wordnet3:"),
    (Category.SeaCreatures, "Giant squid", "wordnet3:"),
    (Category.Movies, "Godzilla Minus One", "wikidata:"),
    (Category.TVShows, "Abbott Elementary", "wikidata:"),
    (Category.IndoorSports, "Futsal", "wikidata:"),
    (Category.OutdoorSports, "Disc golf", "wikidata:"),
    (Category.VideoGames, "Return of the Obra Dinn", "wikidata:"),
    (Category.ClothingBrand, "Stüssy", "wikidata:"),
    (Category.ShoesBrand, "Brooks Running", "wikidata:"),
    (Category.WatchesBrand, "Grand Seiko", "wikidata:"),
    (Category.PerfumeBrand, "Acqua di Parma", "wikidata:"),
    (Category.AutomobileBrand, "BYD", "wikidata:"),
    (Category.ElectronicsBrand, "Fairphone", "wikidata:")
};
foreach (var (category, answer, source) in sourcedAnswers)
    Require(Id(category, answer).StartsWith(source, StringComparison.Ordinal), $"Sourced {category} answer");

Require(Id(Category.Food, "Donut") == Id(Category.SweetBakery, "Doughnut"), "Source aliases survive parent category merging");
Require(Id(Category.Brands, "HP") == Id(Category.ElectronicsBrand, "Hewlett Packard"), "Brand abbreviations share an identity");
Require(Id(Category.Things, "Dustbin") == Id(Category.HouseholdItems, "Trash Can"), "Household regional names share an identity");
Require(Id(Category.IndoorSports, "Indoor Soccer") == Id(Category.IndoorSports, "Futsal"), "Futsal alias resolves");
Require(Id(Category.OutdoorSports, "Canoeing") != Id(Category.OutdoorSports, "Kayaking") &&
        !database.IsValidWord(Category.OutdoorSports, "Canoeing/Kayaking"), "Combined sports labels become distinct answers");
Require(Id(Category.IndoorSports, "Billiards") != Id(Category.IndoorSports, "Pool") &&
        Id(Category.IndoorSports, "Pocket Billiards") == Id(Category.IndoorSports, "Pool"), "Distinct cue sports keep different identities");
Require(!database.IsValidWord(Category.Vegetables, "Gumbo") &&
        !database.IsValidWord(Category.Movies, "Abbott Elementary") &&
        !database.IsValidWord(Category.HouseholdItems, "HP (Hewlett-Packard)") &&
        !database.IsValidWord(Category.ElectronicsBrand, "HP (Hewlett-Packard)"), "Wrong categories and explanatory notes are rejected");
Require(database.IsValidWord(Category.AnimalBirds, "Centipede") &&
        !database.IsValidWord(Category.Insects, "Centipede"), "Centipede is an animal without being an insect");
Require(database.IsValidWord(Category.IndoorSports, "Curling") &&
        !database.IsValidWord(Category.OutdoorSports, "Curling"), "Curling stays in Indoor Sports");

AlphabetManager.SetSelectedLetter('B');
Require(AlphabetManager.StartsWithSelectedLetter("Bombay") && !AlphabetManager.StartsWithSelectedLetter("Mumbai") &&
    Id(Category.Cities,"Bombay")==Id(Category.Cities,"Mumbai"),"The actual accepted spelling determines the round letter");
AlphabetManager.SetSelectedLetter('A');
Require(AlphabetManager.StartsWithSelectedLetter("Åland"),"An accented initial qualifies for its base letter");

for(int index=0;index<36;index++)
{
    string used="";
    var difficulty=(Difficulty)(index%3);
    for(int round=0;round<3;round++)
    {
        var selected=DifficultySettings.CreateRound(difficulty,used);
        if(selected.Categories.Count!=6 || used.Contains(selected.Letter))
            throw new Exception("Round generation returned invalid cards or reused a letter");
        foreach(Category category in selected.Categories)
        {
            string word=database.GetRandomWordStartingWith(category,selected.Letter);
            AlphabetManager.SetSelectedLetter(selected.Letter);
            if(!database.IsValidWord(category,word) || !AlphabetManager.StartsWithSelectedLetter(word))
                throw new Exception($"An AI answer failed validation in {category}");
        }
        used+=selected.Letter;
    }
}
checks.Add("108 generated rounds and 648 AI answers");

string united=Id(Category.Countries,"USA");
for(int index=0;index<50;index++)
{
    string word=database.GetRandomWordStartingWith(Category.Countries,'U',new List<string>{"U.S.A."});
    if(word==null || Id(Category.Countries,word)==united)throw new Exception("A bot repeated an excluded alias");
}
checks.Add("AI excludes equivalent spellings");

AlphabetManager.SetSelectedLetter('N');
var temp=new GameObject("Catalog QA");
try
{
    var scorer=temp.AddComponent<AnswerValidator>();
    var round=new RoundData(1);
    round.AddAnswer(new PlayerAnswer("host",Category.Cities,"NYC"));
    round.AddAnswer(new PlayerAnswer("guest",Category.Cities,"New York City"));
    round.AddAnswer(new PlayerAnswer("host",Category.Countries,"Norway"));
    round.AddAnswer(new PlayerAnswer("guest",Category.Countries,"Paris"));
    scorer.ValidateAndScoreAnswers(round);
    Require(round.playerScores["host"]==15 && round.playerScores["guest"]==5 &&
        round.allAnswers[Category.Cities].All(a=>a.answerType==AnswerType.Shared),"Two-player scores share points by identity");

    AlphabetManager.SetSelectedLetter('D');
    var foodRound = new RoundData(2);
    foodRound.AddAnswer(new PlayerAnswer("host", Category.SweetBakery, "Doughnut"));
    foodRound.AddAnswer(new PlayerAnswer("guest", Category.SweetBakery, "Donut"));
    scorer.ValidateAndScoreAnswers(foodRound);
    Require(foodRound.playerScores["host"] == 5 && foodRound.playerScores["guest"] == 5,
        "Sourced regional spellings share points");

    AlphabetManager.SetSelectedLetter('N');
    var four=temp.AddComponent<FourPlayerMatchCoordinator>();
    var result=new FourPlayerMatchResult();
    var submitted=new Dictionary<string,Dictionary<string,string>>();
    var words=new[]{"NYC","New York City","Nairobi","Paris"};
    for(int index=0;index<words.Length;index++)
    {
        string player=index.ToString();
        result.playerScores.Add(new PlayerMatchScore { playerId=player, username=player });
        submitted[player]=new Dictionary<string,string>{{"Cities",words[index]}};
    }
    typeof(FourPlayerMatchCoordinator).GetMethod("CalculateCategoryScores",BindingFlags.Instance|BindingFlags.NonPublic)
        .Invoke(four,new object[]{result,Category.Cities,submitted});
    Require(result.playerScores.Select(score=>score.categoryScores["Cities"]).SequenceEqual(new[]{5,5,10,0}),
        "Four-player scores use the same identities and letter check");
}
finally
{
    UnityEngine.Object.Destroy(temp);
}
return new { count=checks.Count, checks };

# Wordiology answer data

The game builds its lookup from local word lists and versioned answer catalogs. Runtime validation is offline. An answer entry provides a stable ID, a category, a display name, and approved spellings. Different spellings of the same entry share points when both satisfy the round letter. Keep category membership explicit if an answer belongs in multiple subcategories.

## Sources

- **GeoNamesPlaces.json** contains a modified subset of the GeoNames country and city data, licensed [CC BY 4.0](https://creativecommons.org/licenses/by/4.0/). Credit goes to [GeoNames](https://www.geonames.org/). The subset was produced from [countryInfo.txt and cities15000.zip](https://download.geonames.org/export/dump/), with only names, approved source transliterations, and stable identifiers retained.
- **CategoryVocabulary.json** combines reviewed senses from [Princeton WordNet 3.0](https://wordnetcode.princeton.edu/3.0/WNdb-3.0.tar.gz) with names from the [SSA national baby-name statistics](https://www.ssa.gov/oact/babynames/background.html), via the [public CSV snapshot](https://github.com/hadley/data-baby-names). Only selected spellings and IDs ship. The full [WordNet license notice](https://wordnet.princeton.edu/license-and-commercial-use) is embedded in the catalog. The SSA selection uses up to 20 names per letter based on frequencies from 1970 onward in the snapshot.
- **WikidataCategories.json** contains reviewed public figures, titles, brands, and sports identified by [Wikidata item IDs](https://www.wikidata.org/wiki/Wikidata:Data_access) and licensed under [CC0](https://creativecommons.org/publicdomain/zero/1.0/). The build uses English Wikipedia to find item IDs and ships no article text.
- **AnswerCatalog.json** contains Wordiology's reviewed additions and aliases. Reuse the source ID when adding spellings for an existing entry. A reviewed spelling takes precedence over a sourced spelling, and exact sourced names take precedence over sourced aliases and legacy list entries.

## Updates

Regenerate the GeoNames subset with the downloaded extracts:

    python Tools/WordDatabase/build-geonames-catalog.py countryInfo.txt cities15000.zip Assets/Resources/WordDatabase/GeoNamesPlaces.json --version 2

Regenerate the other catalogs with their reviewed selection files:

    python Tools/WordDatabase/build-lexicon-catalog.py WNdb-3.0.tar.gz Tools/WordDatabase/wordnet-selection.txt baby-names.csv Assets/Resources/WordDatabase/CategoryVocabulary.json --version 1
    python Tools/WordDatabase/build-wikidata-catalog.py Tools/WordDatabase/wikidata-selection.txt Assets/Resources/WordDatabase/WikidataCategories.json --version 1

Check category membership and aliases before publishing a new snapshot. Keep explanations out of accepted spellings and list distinct answers individually. Increment the changed catalog's version for a new release. Increment the reviewed catalog version when changing the base word lists. Photon incorporates each catalog version and the matcher version into matchmaking so scoring remains consistent across clients.

## Verification

Run the regression checks in an isolated Editor in Play Mode from Main Menu:

    unity command --project-path "<project>" --caller plugin --skill unity-pipeline script eval -- --file "<workspace>/Tools/WordDatabase/verify-answer-catalog.cs"

The checks cover sourced answers in each non-geography subcategory, aliases in all eight main categories, geography and category boundaries, spelling and round-letter rules, two- and four-player scoring, and generated cards and AI answers.

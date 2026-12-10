-- =====================================================================
-- Ref Lab - Phase 3 reconciliation report R03
--
-- What it reports
--   Every price-list line whose logical key - the price-list name together with the test simple name - is carried by more than one row.
--
-- The index that this report gates
--   The unique index on PriceLists(TestSimpleName, PriceListName), which Phase 3 creates in a migration of its own.
--
-- What the owner must do with what it finds
--   An empty result set means the index can be applied.
--   A row in the result set means the index cannot be applied yet: the owner
--   resolves the duplicate out of band - this report never deletes and never
--   rewrites a row - and runs the report again until it is empty.
--
-- The statement is written in the subset of SQL that SQL Server and SQLite
-- share, so that the same text runs against the laboratory database and
-- against the integration-test database that proves the script.
-- =====================================================================

SELECT TestSimpleName AS DuplicateKey,
       PriceListName AS DuplicateKeyPart,
       COUNT(*) AS RowCount
FROM PriceLists
GROUP BY TestSimpleName, PriceListName
HAVING COUNT(*) > 1
ORDER BY TestSimpleName, PriceListName;

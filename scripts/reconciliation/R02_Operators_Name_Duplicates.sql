-- =====================================================================
-- Ref Lab - Phase 3 reconciliation report R02
--
-- What it reports
--   Every operator name that more than one operator row carries.
--
-- The index that this report gates
--   The unique index on Operators.Name, which is already part of the schema. This report is the check that the index holds.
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

SELECT Name AS DuplicateKey,
       COUNT(*) AS RowCount
FROM Operators
GROUP BY Name
HAVING COUNT(*) > 1
ORDER BY Name;

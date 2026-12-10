-- =====================================================================
-- Ref Lab - Phase 3 reconciliation report R04
--
-- What it reports
--   Every accession number - the legacy identifier of the order - that more than one order row carries.
--
-- The index that this report gates
--   The unique index on PatientOrders.LegacyIdentifier, which Phase 3 creates in a migration of its own. The owner decided on 2026-12-10 (DEC-21.5, option OPT-A) that an accession number is unique, always.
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

--   The column is nullable. The unique index is created over the rows that
--   carry an accession number, so the group of rows without one does not
--   block it; the group is reported so that the owner sees how many visits
--   carry no accession number at all.
SELECT LegacyIdentifier AS DuplicateKey,
       COUNT(*) AS RowCount
FROM PatientOrders
GROUP BY LegacyIdentifier
HAVING COUNT(*) > 1
ORDER BY LegacyIdentifier;

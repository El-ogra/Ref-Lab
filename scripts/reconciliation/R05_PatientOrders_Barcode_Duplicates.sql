-- =====================================================================
-- Ref Lab - Phase 3 reconciliation report R05
--
-- What it reports
--   Every barcode that more than one order row carries.
--
-- The index that this report gates
--   The unique index on PatientOrders.Barcode, which Phase 3 creates in a migration of its own.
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
--   carry a barcode, so the group of rows without one does not block it.
SELECT Barcode AS DuplicateKey,
       COUNT(*) AS RowCount
FROM PatientOrders
GROUP BY Barcode
HAVING COUNT(*) > 1
ORDER BY Barcode;

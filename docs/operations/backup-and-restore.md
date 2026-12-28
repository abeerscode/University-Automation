# Backup and restore

For the System Administrator and whoever runs the server. It covers FR-SEC-13, NFR-AVL-02, NFR-AVL-03 and NFR-SEC-04.

> **Deferred to the deployment phase** (product owner, questions.md Q-17, 2026-12-22). In development the database runs in
> Docker and no backup is set up. The tools below are built but stay idle until the hosting, storage and the people
> responsible are known. Set them up then, before go-live.

## What the system does

- Every day from 02:00 (Dhaka) it makes a full backup, and every hour a log backup. At most one hour of work can be lost.
- SQL Server encrypts each file with AES-256 and a certificate.
- The site copies each file to a second place.
- It keeps 30 daily and 12 monthly full backups. The log backups stay as long as the daily ones.
- The page Administration > Backups shows the state and says what to do when something is wrong. There you can also make a
  backup at once, test a restore and record a recovery.

It does **not** back up the folder of uploaded files (`FileStore__Folder`), the key of these files (`FileStore__Key`), the key
of the NID and birth registration numbers (`PersonalData__Key`) or the certificate below. Copy the folder every day with the tools
of the server. Keep the two keys and the certificate in a safe place apart from the backups. Without `PersonalData__Key` the
numbers in a restored database cannot be read.

## Set it up once

1. Make the certificate on the SQL Server and save it. **Without the saved certificate no backup can be restored on
   another server.**

   ```sql
   USE master;
   CREATE MASTER KEY ENCRYPTION BY PASSWORD = '<a long password>';   -- only if there is none yet
   CREATE CERTIFICATE UasBackup WITH SUBJECT = 'UAS backups', EXPIRY_DATE = '20361231';
   BACKUP CERTIFICATE UasBackup TO FILE = '<safe folder>/UasBackup.cer'
       WITH PRIVATE KEY (FILE = '<safe folder>/UasBackup.key', ENCRYPTION BY PASSWORD = '<another long password>');
   ```

2. Check that the database keeps its full log: `ALTER DATABASE UniversityAutomationDb SET RECOVERY FULL;`
3. Make a backup folder that SQL Server may write to and the site may read and delete from, and a folder at another
   place (for example a mounted share) that the site may write to.
4. Give the SQL login of the site these rights: the role `db_backupoperator` in the database, the server role
   `dbcreator` (for the restore test, which makes a copy and removes it), and
   `GRANT VIEW DEFINITION ON CERTIFICATE::UasBackup` in `master`, for which the login needs a user there.
5. Set these environment variables of the site and start it again:

   | Variable | Value |
   |---|---|
   | `Backup__Folder` | the backup folder as SQL Server sees it. Empty: no backups |
   | `Backup__SiteFolder` | the same folder as the site sees it; only when the path differs |
   | `Backup__OffsiteFolder` | the folder at the other place |
   | `Backup__Certificate` | `UasBackup` |
   | `Backup__DailyHour` | the hour of the full backup, 0 to 23; 2 when not set |

6. Open Administration > Backups, press "Back up now" and then "Test a restore".

SQL Server Express cannot encrypt backups. Use the Standard edition or higher.

## Every three months

Press "Test a restore" at a quiet hour. The server needs free space for a second copy of the database. The test restores
the newest full backup and all log backups after it, checks the copy for damage and removes it.

## Recovery

1. Stop the site.
2. On a new server, first create the master key and restore the certificate:
   `CREATE CERTIFICATE UasBackup FROM FILE = '...cer' WITH PRIVATE KEY (FILE = '...key', DECRYPTION BY PASSWORD = '...');`
3. If the old database can still be reached, save the last transactions before anything else, with the time now in Dhaka in
   the name: `BACKUP LOG UniversityAutomationDb TO DISK = '<backup folder>/UniversityAutomationDb_yyyyMMdd_HHmmss_log.trn'
   WITH NO_TRUNCATE, CHECKSUM, ENCRYPTION (ALGORITHM = AES_256, SERVER CERTIFICATE = UasBackup);`
4. Open [restore-uas.sql](restore-uas.sql), set the four values at the top and run it. It makes a new database and changes
   no other.
5. Look at the result line. Check some recent records in the new database.
6. Rename the databases, so that the new one gets the old name. Keep the old one until everything is checked.
7. Give the SQL login of the site its user and rights in the new database, if this is another server.
8. Restore the folder of uploaded files, set `FileStore__Key` and `PersonalData__Key` to the saved keys, start the site, press "Back up now", and record the recovery on the same page.

The limit for a recovery is 8 hours.

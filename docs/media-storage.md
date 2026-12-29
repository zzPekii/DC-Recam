# Listing media storage

Provision a Standard GPv2 storage account with HTTPS required and anonymous blob access disabled.
Create the private container `listing-media`. Set `MediaStorage__ServiceUri` to the account's HTTPS
blob endpoint and `MediaStorage__Container` to the container name. Enable the API's managed identity.
Grant Storage Blob Data Contributor on the container and Storage Blob Delegator on the storage
account. For local development grant the same roles to the developer identity and run `az login`.
Apply the AddMediaAssetBlobName migration before deploying the API.

The owning photography company posts multipart field `file` to
`/api/listingcases/{id}/media`. JPEG, PNG and common MP4 file headers are accepted up to 100 MiB.
Allow multipart overhead at the reverse proxy. The 201 body includes mediaId, contentUrl and access.
Use access.url for playback. To refresh, fetch contentUrl with the user's bearer token and use the
returned url and expiresAt. The same flow applies to relative /api/media/ links in listing responses.
Existing external URLs can still be displayed directly. Keep SAS query strings and response bodies
out of logs and telemetry. Anyone holding the link can read the blob until it expires (10 minutes).
Soft deletion prevents new links. The API and client need network access to the blob endpoint.

## Backup and recovery

Enable blob versioning and blob/container soft delete. In Azure Backup create a Backup vault,
grant its managed identity Storage Account Backup Contributor on the source account, and configure
vaulted backup for listing-media. Start with daily backups retained for 30 days and align the
policy with the required recovery window. Monitor job failures and back up SQL on a matching schedule.
To recover, select a recovery point and restore into a separate supported account. Verify content
and copy it back under the exact BlobName. Recover missing SQL rows from the matching SQL backup.
Verify by opening an image and playing a video as an assigned user. Rehearse recovery regularly.

If SQL fails after upload, a private orphan may remain. Periodically inventory blobs older than
24 hours and compare names with all SQL media rows, including soft-deleted records. Confirm the
database and account belong to the same environment and review unmatched files before removing them.

- [Delegation SAS and roles](https://learn.microsoft.com/azure/storage/blobs/storage-blob-user-delegation-sas-create-dotnet)
- [Blob backup and recovery](https://learn.microsoft.com/azure/backup/blob-backup-overview)

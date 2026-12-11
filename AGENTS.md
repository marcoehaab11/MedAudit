# Working on Planora

Planora is a multi-tenant clinic application. The stack is ASP.NET Core, PostgreSQL, Redis, Angular, a background worker, and Nginx.

## Protect clinic data

- Use synthetic clinic, patient, staff, and email data for local work, screenshots, test artifacts, and staging. Keep environment files, raw logs, exports, backups, and credentials out of Git and external tools.
- Preserve database row-level security, EF tenant filters, and API permissions. Check the active clinic on every private operation, including lookups by ID. Permission changes and account or subscription revocation must take effect on existing sessions.
- If a change uses `IgnoreQueryFilters()`, an internal database access scope, or raw SQL, verify the explicit tenant predicate and exercise the path with the restricted PostgreSQL runtime role. Keep runtime roles separate from migration and backup roles.
- Keep invitation, reset, booking-management, and session credentials out of request logs, URLs recorded in logs, and test output. Send invitation emails through the configured mail queue and use a local SMTP sink for testing.

## Preserve account and compensation rules

- Keep new accounts and invitations for existing accounts distinct. An existing-account invitation attaches a membership to the active branch after acceptance. Test that permissions resolve from the selected branch.
- A positive optional daily rate is added to the existing percentage commission. Blank or zero means percentage only. Daily pay accrues once per manually approved doctor work date at that day's effective rate. Keep daily pay and commission separate in API and UI totals.

## Verify changes

- Build and test the affected .NET and Angular projects. Use integration tests for authentication, clinic isolation, authorization, and database changes. Verify migrations and their rollback on disposable PostgreSQL with production-like roles.
- Measure PostgreSQL under a representative workload before tuning, and compare with the same dataset, time window, and workload afterward. Use `docs/planora-performance-security-plan.md` for the KVM 2 workload, current limits, and acceptance thresholds. Revalidate on staging before relying on the local sizing estimate.
- Keep the required `SemSec scan` check and existing CI active. Investigate findings at the relevant code path. Keep a suppression narrow and document the finding and why it is a false positive.
- Use a feature branch and pull request. Verify the checks for the exact commit and smoke-test the affected flow on staging before releasing. Production migrations, deploys, and changes to live data require the release owner's explicit direction.

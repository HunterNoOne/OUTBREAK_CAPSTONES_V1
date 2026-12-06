---
trigger: always_on
---

# Clean Code & Test Alignment

- **No redundant comments:** Write clean, self-explanatory code. Do not add section banners, obvious `Arrange/Act/Assert` comments, or comments that restate what the code already says. Remove stale comments whenever features are changed or removed.
- **No dead or legacy tests:** When a feature or service is removed or unused (e.g., OTP, `EmailService`, legacy Quiz/`NormalizeVietnamese`), delete its corresponding unit tests and fakes instead of keeping them.
- **Test actual endpoints:** Do not leave skipped tests (`[Fact(Skip = ...)]`) for endpoints that do not exist. Always align API and integration tests with the actual endpoints currently implemented in `Outbreak.Api`.

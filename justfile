set windows-shell := ["pwsh", "-NoProfile", "-Command"]

# List commands.
default:
    @just --list

# Restore tools and validate local paths.
setup:
    @./setup.ps1

# Compile both runtimes.
build:
    @./scripts/tasks.ps1 build

# Clean generated build files.
clean:
    @./scripts/tasks.ps1 clean

# Show the current release version.
version:
    @./scripts/tasks.ps1 version

# Increment major, minor, patch, alpha or beta, or promote to stable.
bump $part $channel="":
    @./scripts/tasks.ps1 bump $env:part $env:channel

# Build and refresh the tracked distributions.
package:
    @./scripts/tasks.ps1 package

# Check committed packages and run tests without a game installation.
ci:
    @./scripts/tasks.ps1 ci

# Test and compare existing distributions with a fresh build.
verify:
    @./scripts/tasks.ps1 verify

# Verify and push the branch and tag to trigger GitHub publication.
release:
    @./scripts/tasks.ps1 release

# Validate the existing packages without game references.
verify-packages: ci

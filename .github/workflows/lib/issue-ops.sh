#!/bin/bash
# GitHub issue operations for Picker

# Cache for label existence to avoid repeated checks
LABEL_EXISTS_CACHE=""

# Ensure conflict label exists
ensure_label_exists() {
    # Use cache to avoid repeated checks
    if [ "$LABEL_EXISTS_CACHE" = "true" ]; then
        return 0
    fi
    
    if [ "$LABEL_EXISTS_CACHE" = "false" ]; then
        return 1
    fi
    
    log_debug "Checking if label '$CONFLICT_LABEL' exists..." >&2
    
    # Check if label exists using a simpler approach
    local label_check
    label_check=$(gh label list --limit 1000 2>/dev/null | grep -F "$CONFLICT_LABEL")
    
    if [ -n "$label_check" ]; then
        log_debug "Label '$CONFLICT_LABEL' found" >&2
        LABEL_EXISTS_CACHE="true"
        return 0
    fi
    
    # Try to create label
    log_info "Creating label '$CONFLICT_LABEL'..."
    local create_output
    create_output=$(gh label create "$CONFLICT_LABEL" \
        --description "Cherry-pick conflict requiring manual resolution" \
        --color "d73a4a" 2>&1)
    
    if [ $? -eq 0 ] || [[ "$create_output" == *"already exists"* ]]; then
        log_debug "Label created or already exists" >&2
        LABEL_EXISTS_CACHE="true"
        return 0
    fi
    
    # Check again after failed creation
    label_check=$(gh label list --limit 1000 2>/dev/null | grep -F "$CONFLICT_LABEL")
    if [ -n "$label_check" ]; then
        log_debug "Label '$CONFLICT_LABEL' found after creation attempt" >&2
        LABEL_EXISTS_CACHE="true"
        return 0
    fi
    
    log_warn "Could not create or find label '$CONFLICT_LABEL' - will proceed without it"
    log_debug "Create output: $create_output" >&2
    LABEL_EXISTS_CACHE="false"
    return 1
}

# Parse upstream for display in issue
parse_upstream_for_display() {
    local upstream=$1
    
    if [[ "$upstream" == *"/"*":"* ]]; then
        # External repo format: owner/repo:branch -> use owner/repo
        echo "$upstream" | cut -d':' -f1
    elif [[ "$upstream" == *":"* ]]; then
        # Same repo, different owner format: owner:branch
        echo "$upstream" | cut -d':' -f1
    else
        # Just branch name - use current repo
        echo "origin"
    fi
}

# Count conflicts in working directory
count_conflicts() {
    git diff --name-only --diff-filter=U 2>/dev/null | wc -l
}

# Create GitHub issue for cherry-pick conflict
create_conflict_issue() {
    local base_branch=$1
    local upstream=$2
    local commit_sha=$3
    local commit_msg=$4
    local commit_number=$5
    local total_commits=$6
    
    # Validate required parameters
    if [ -z "$base_branch" ] || [ -z "$upstream" ] || [ -z "$commit_sha" ] || [ -z "$commit_msg" ]; then
        log_error "Missing required parameters for create_conflict_issue"
        return 1
    fi
    
    local short_sha=$(echo "$commit_sha" | cut -c1-7)
    local upstream_repo=$(parse_upstream_for_display "$upstream")
    
    # Validate upstream_repo was parsed successfully
    if [ -z "$upstream_repo" ]; then
        log_error "Failed to parse upstream repository from: $upstream"
        upstream_repo="unknown"
    fi
    
    local title="Pull ${upstream_repo} commit '${commit_msg}'"
    
    # Count conflicts
    local conflict_count=$(count_conflicts)
    local conflict_text=""
    if [ "$conflict_count" -eq 1 ]; then
        conflict_text="This commit has 1 conflict"
    else
        conflict_text="This commit has ${conflict_count} conflicts"
    fi
    
    # Ensure label exists before creating issue
    local use_label=true
    if ! ensure_label_exists; then
        use_label=false
    fi
    
    # Double-check if issue already exists (safety net)
    local existing_issue=""
    log_debug "Checking for existing issues with commit $commit_sha" >&2
    
    if [ "$use_label" = true ]; then
        existing_issue=$(gh issue list \
            --label "$CONFLICT_LABEL" \
            --state open \
            --search "$commit_sha in:body" \
            --json number,url \
            --jq ".[0].number" 2>/dev/null)
    else
        existing_issue=$(gh issue list \
            --state open \
            --search "$commit_sha in:body" \
            --json number,url \
            --jq ".[0].number" 2>/dev/null)
    fi
    
    if [ -n "$existing_issue" ] && [ "$existing_issue" != "null" ]; then
        log_warn "Issue #$existing_issue already exists for commit $short_sha (safety check)"
        return 0
    fi
    
    local body="Failed to automatically cherry-pick commit from upstream.

**${conflict_text}**

**Target branch:** \`${base_branch}\`  
**Source:** \`${upstream}\`  
**Commit:** ${upstream_repo}@${commit_sha}  
**Message:** ${commit_msg}

To resolve this conflict manually, run:

\`\`\`bash
git cherry-pick -ex ${commit_sha}
\`\`\`

Once you've manually cherry-picked this commit, **close this issue**. The picker will then skip this commit on future runs.

---

<sub>Automated message from picker bot</sub>"
    
    log_info "Creating conflict issue (${conflict_count} conflicts)..." >&2
    
    # Create issue using GitHub CLI
    local create_output
    local gh_args=(--title "$title" --body "$body")
    
    # Add label if it exists
    if [ "$use_label" = true ]; then
        gh_args+=(--label "$CONFLICT_LABEL")
    fi
    
    # Create the issue and capture all output (including GraphQL errors)
    create_output=$(gh issue create "${gh_args[@]}" 2>&1)
    
    # Check if issue was created by looking for GitHub issue URL in output
    # Ignore GraphQL errors - if URL is present, issue was created successfully
    if [[ "$create_output" =~ https://github.com/.*/issues/[0-9]+ ]]; then
        log_info "✓ Created conflict issue: ${BASH_REMATCH[0]}" >&2
        return 0
    fi
    
    # If no URL found, treat as failure
    log_error "Failed to create issue: $create_output" >&2
    return 1
}

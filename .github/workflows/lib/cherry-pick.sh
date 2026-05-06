#!/bin/bash
# Cherry-pick logic for Picker

# Process a single commit
process_single_commit() {
    local commit_sha=$1
    local commit_number=$2
    local commit_count=$3
    local base_branch=$4
    local upstream=$5
    local upstream_ref=$6
    
    local short_sha=$(echo "$commit_sha" | cut -c1-7)
    local commit_msg=$(git log -1 --format=%s "$commit_sha")
    
    # All logs to stderr to keep stdout clean
    log_info "[$commit_number/$commit_count] Checking $short_sha: $commit_msg" >&2
    
    # Check if commit modifies workflow files and fail if it does
    if git diff-tree --no-commit-id --name-only -r "$commit_sha" | grep -q '^\.github/workflows/'; then
        log_warn "  ✗ Modifies workflow files - cannot cherry-pick" >&2
        
        # Create issue for manual resolution
        create_conflict_issue "$base_branch" "$upstream" "$commit_sha" "$commit_msg" "$commit_number" "$commit_count"
        
        echo "failed:$short_sha (workflow)"
        return 1
    fi
    
    # Check if already cherry-picked (in last 50 commits)
    if check_if_already_picked "$commit_sha" "$base_branch"; then
        log_info "  ✓ Already cherry-picked (found in branch history) - skipping" >&2
        echo "success"
        return 0
    fi
    
    # Check if issue exists (open or closed)
    if issue_status=$(check_if_issue_exists "$commit_sha"); then
        if [[ "$issue_status" == open:* ]]; then
            issue_number="${issue_status#open:}"
            log_warn "  ✗ Open issue #$issue_number exists - still failing, skipping retry" >&2
            echo "failed:$short_sha (issue #$issue_number)"
            return 1
        elif [[ "$issue_status" == closed:* ]]; then
            issue_number="${issue_status#closed:}"
            log_info "  ✓ Closed issue #$issue_number - was manually resolved, skipping" >&2
            echo "success"
            return 0
        fi
    fi
    
    # Try to cherry-pick with histogram diff algorithm (better at detecting refactorings)
    log_info "  Attempting cherry-pick..." >&2
    
    # Redirect git output to stderr to keep stdout clean
    if git cherry-pick -X diff-algorithm=histogram -x "$commit_sha" >&2 2>&1; then
        # Check if there are conflicts (cherry-pick can return 0 even with conflicts)
        if git status | grep -q "Unmerged paths"; then
            log_warn "  ✗ Conflict detected" >&2
            
            # Create issue for manual resolution (BEFORE aborting so we can count conflicts)
            create_conflict_issue "$base_branch" "$upstream" "$commit_sha" "$commit_msg" "$commit_number" "$commit_count"
            
            # Abort the cherry-pick
            git cherry-pick --abort 2>/dev/null || true
            
            echo "failed:$short_sha"
            return 1
        fi
        
        log_info "  ✓ Successfully cherry-picked" >&2
        echo "success"
        return 0
    else
        # Cherry-pick command itself failed - check if there are conflicts
        if git status | grep -q "Unmerged paths"; then
            log_warn "  ✗ Cherry-pick failed with conflicts" >&2
            
            # Create issue for manual resolution (BEFORE aborting so we can count conflicts)
            create_conflict_issue "$base_branch" "$upstream" "$commit_sha" "$commit_msg" "$commit_number" "$commit_count"
            
            # Abort the cherry-pick
            git cherry-pick --abort 2>/dev/null || true
            
            echo "failed:$short_sha"
            return 1
        else
            # Non-conflict failure
            log_warn "  ✗ Failed to cherry-pick (non-conflict error)" >&2
            
            # Abort the cherry-pick
            git cherry-pick --abort 2>/dev/null || true
            
            # Create issue for manual resolution
            create_conflict_issue "$base_branch" "$upstream" "$commit_sha" "$commit_msg" "$commit_number" "$commit_count"
            
            echo "failed:$short_sha"
            return 1
        fi
    fi
}

# Cherry-pick commits from upstream
cherry_pick_commits() {
    local base_branch=$1
    local upstream=$2
    
    # Validate required parameters
    if [ -z "$base_branch" ] || [ -z "$upstream" ]; then
        log_error "Missing required parameters for cherry_pick_commits"
        return 1
    fi
    
    log_info "Processing: $upstream → $base_branch"
    
    # Parse upstream format
    IFS='|' read -r remote_name remote_branch repo_url <<< "$(parse_upstream "$upstream")"
    
    # Validate parsing result
    if [ -z "$remote_name" ] || [ -z "$remote_branch" ]; then
        log_error "Failed to parse upstream: $upstream"
        return 1
    fi
    
    # Add remote if needed (external repo)
    if [ -n "$repo_url" ]; then
        if ! add_remote "$remote_name" "$repo_url"; then
            log_error "Failed to add remote, aborting"
            return 1
        fi
    fi
    
    # Setup branch
    if ! setup_branch "$base_branch"; then
        log_error "Failed to setup branch, aborting"
        return 1
    fi
    
    # Get commits to pick
    local upstream_ref="${remote_name}/${remote_branch}"
    if ! commits=$(get_commits_to_pick "$base_branch" "$upstream_ref"); then
        log_info "No new commits to cherry-pick"
        return 0
    fi
    
    local commit_count=$(echo "$commits" | wc -l)
    local success_count=0
    local failed_count=0
    local commit_number=0
    local failed_commits=()
    
    log_info "Starting cherry-pick process (graceful mode: continues on failures)"
    
    for commit_sha in $commits; do
        commit_number=$((commit_number + 1))
        
        # Capture only the return value (success/failed:xxx), redirect all output to stderr
        result=$(process_single_commit "$commit_sha" "$commit_number" "$commit_count" "$base_branch" "$upstream" "$upstream_ref")
        
        if [[ "$result" == "success" ]]; then
            success_count=$((success_count + 1))
        else
            failed_count=$((failed_count + 1))
            # Extract the short sha from "failed:abc1234" or "failed:abc1234 (issue #42)"
            failed_info="${result#failed:}"
            failed_commits+=("$failed_info")
        fi
    done
    
    # Summary
    log_separator
    log_info "Cherry-pick Summary:"
    log_info "  Total commits: $commit_count"
    log_info "  ✓ Successful: $success_count"
    log_info "  ✗ Failed: $failed_count"
    if [ $failed_count -gt 0 ]; then
        log_warn "  Failed commits: ${failed_commits[*]}"
        log_warn "  Issues created for manual resolution"
    fi
    log_separator
    
    # Push all cherry-picked commits
    push_commits "$base_branch" "$success_count"
    
    # Return success if at least some commits worked
    return 0
}

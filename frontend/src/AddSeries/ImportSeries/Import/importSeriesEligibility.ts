import Guid from 'typings/Guid';
import type { ImportSeriesItem } from './importSeriesStore';

type ImportSeriesEligibilityItem = Pick<
  ImportSeriesItem,
  'id' | 'selectedSeries' | 'groupKey'
>;

export type ImportSeriesEligibility =
  | 'ready'
  | 'unmatched'
  | 'existing'
  | 'duplicate';

export interface ImportSeriesEligibilityResult {
  eligibilityById: Map<string, ImportSeriesEligibility>;
  duplicateIdsByForeignSeriesId: Map<Guid, string[]>;
}

export interface ImportSeriesSelectionResult {
  importableIds: string[];
  duplicateIdsToDeselect: Set<Guid>;
}

export function getImportSeriesSelection(
  {
    eligibilityById,
    duplicateIdsByForeignSeriesId,
  }: ImportSeriesEligibilityResult,
  selectedIds: string[]
): ImportSeriesSelectionResult {
  const selectedIdSet = new Set(selectedIds);
  const chosenDuplicateIds = new Set<Guid>();
  const duplicateIdsToDeselect = new Set<Guid>();

  duplicateIdsByForeignSeriesId.forEach((duplicateIds) => {
    let hasChosenId = false;

    duplicateIds.forEach((duplicateId) => {
      if (!selectedIdSet.has(duplicateId)) {
        return;
      }

      if (hasChosenId) {
        duplicateIdsToDeselect.add(duplicateId);
      } else {
        chosenDuplicateIds.add(duplicateId);
        hasChosenId = true;
      }
    });
  });

  const importableIds = selectedIds.filter((id) => {
    const status = eligibilityById.get(id);

    return status === 'ready' || chosenDuplicateIds.has(id);
  });

  return { importableIds, duplicateIdsToDeselect };
}

export function getImportSeriesEligibility(
  items: ImportSeriesEligibilityItem[],
  existingForeignSeriesIds: Set<Guid>
): ImportSeriesEligibilityResult {
  const idsByForeignSeriesId = items.reduce<Map<Guid, string[]>>(
    (ids, item) => {
      const foreignSeriesId = item.selectedSeries?.foreignSeriesId;

      if (foreignSeriesId != null && !item.groupKey) {
        const existingIds = ids.get(foreignSeriesId);

        if (existingIds) {
          existingIds.push(item.id);
        } else {
          ids.set(foreignSeriesId, [item.id]);
        }
      }

      return ids;
    },
    new Map()
  );

  const eligibilityById = items.reduce<Map<string, ImportSeriesEligibility>>(
    (eligibility, item) => {
      const foreignSeriesId = item.selectedSeries?.foreignSeriesId;
      let status: ImportSeriesEligibility = 'unmatched';

      if (
        foreignSeriesId != null &&
        existingForeignSeriesIds.has(foreignSeriesId)
      ) {
        status = item.groupKey ? 'ready' : 'existing';
      } else if (
        foreignSeriesId != null &&
        !item.groupKey &&
        (idsByForeignSeriesId.get(foreignSeriesId)?.length ?? 0) > 1
      ) {
        status = 'duplicate';
      } else if (foreignSeriesId != null) {
        status = 'ready';
      }

      eligibility.set(item.id, status);

      return eligibility;
    },
    new Map()
  );

  const duplicateIdsByForeignSeriesId = new Map<Guid, string[]>();

  idsByForeignSeriesId.forEach((ids, foreignSeriesId) => {
    if (ids.length > 1 && !existingForeignSeriesIds.has(foreignSeriesId)) {
      duplicateIdsByForeignSeriesId.set(foreignSeriesId, ids);
    }
  });

  return {
    eligibilityById,
    duplicateIdsByForeignSeriesId,
  };
}

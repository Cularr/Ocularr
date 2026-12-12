import InteractiveImport from 'InteractiveImport/InteractiveImport';

export default function getListedOccupants(
  listed: InteractiveImport[],
  workIds: number[],
  ownItemIds: number[]
) {
  return listed.filter(
    ({ id, workFileId, works }) =>
      !!workFileId &&
      !ownItemIds.includes(id) &&
      works.some((work) => workIds.includes(work.id))
  );
}

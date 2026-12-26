import { useMemo } from 'react';
import useRootFolders from 'RootFolder/useRootFolders';
import useSeries from 'Series/useSeries';
import { useImportListsData } from 'Settings/ImportLists/ImportLists/useImportLists';

function useProfileInUse(
  id: number | undefined,
  profileKey: 'qualityProfileId' | 'editionProfileId',
  defaultProfileKey: 'defaultQualityProfileId' | 'defaultEditionProfileId'
) {
  const { data: series = [] } = useSeries();
  const importLists = useImportListsData();
  const { data: rootFolders } = useRootFolders();

  return useMemo(() => {
    if (!id) {
      return {
        seriesCount: 0,
        importListCount: 0,
        rootFolderCount: 0,
      };
    }

    return {
      seriesCount: series.filter((s) => s[profileKey] === id).length,
      importListCount: importLists.filter((list) => list[profileKey] === id)
        .length,
      rootFolderCount: rootFolders.filter(
        (folder) => folder[defaultProfileKey] === id
      ).length,
    };
  }, [id, profileKey, defaultProfileKey, series, importLists, rootFolders]);
}

export default useProfileInUse;

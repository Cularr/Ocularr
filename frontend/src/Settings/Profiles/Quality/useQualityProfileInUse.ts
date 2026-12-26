import useProfileInUse from 'Settings/Profiles/useProfileInUse';

function useQualityProfileInUse(id: number | undefined) {
  return useProfileInUse(id, 'qualityProfileId', 'defaultQualityProfileId');
}

export default useQualityProfileInUse;

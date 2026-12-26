import useProfileInUse from 'Settings/Profiles/useProfileInUse';

function useEditionProfileInUse(id: number | undefined) {
  return useProfileInUse(id, 'editionProfileId', 'defaultEditionProfileId');
}

export default useEditionProfileInUse;

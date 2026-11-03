import React from 'react';
import FieldSet from 'Components/FieldSet';
import FormInput from 'Components/Form/FormInput';
import FormInputHelpText from 'Components/Form/FormInputHelpText';
import FormLabel from 'Components/Form/FormLabel';
import FormRow from 'Components/Form/FormRow';
import { EnhancedSelectInputValue } from 'Components/Form/Select/EnhancedSelectInput';
import { inputTypes } from 'Helpers/Props';
import { MetadataSourceSettingsModel } from 'Settings/MetadataSource/useMetadataSourceSettings';
import { InputChanged } from 'typings/inputs';
import { PendingSection } from 'typings/pending';
import translate from 'Utilities/String/translate';

const writeComicTagsOptions: EnhancedSelectInputValue<string>[] = [
  {
    key: 'sync',
    get value() {
      return translate('WriteComicTagsSync');
    },
  },
  {
    key: 'allFiles',
    get value() {
      return translate('WriteComicTagsAllFiles');
    },
  },
  {
    key: 'newFiles',
    get value() {
      return translate('WriteComicTagsNewFiles');
    },
  },
  {
    key: 'no',
    get value() {
      return translate('Never');
    },
  },
];

const writeComicTagsFormatOptions: EnhancedSelectInputValue<string>[] = [
  {
    key: 'comicInfo',
    get value() {
      return translate('ComicTagFormatComicInfo');
    },
  },
  {
    key: 'metronInfo',
    get value() {
      return translate('ComicTagFormatMetronInfo');
    },
  },
  {
    key: 'both',
    get value() {
      return translate('ComicTagFormatBoth');
    },
  },
  {
    key: 'existingOnly',
    get value() {
      return translate('ComicTagFormatExistingOnly');
    },
  },
];

interface WriteComicTagsSettingsProps {
  writeComicTags: PendingSection<MetadataSourceSettingsModel>['writeComicTags'];
  writeComicTagsFormat: PendingSection<MetadataSourceSettingsModel>['writeComicTagsFormat'];
  scrubComicTags: PendingSection<MetadataSourceSettingsModel>['scrubComicTags'];
  onInputChange: (change: InputChanged) => void;
}

function WriteComicTagsSettings({
  writeComicTags,
  writeComicTagsFormat,
  scrubComicTags,
  onInputChange,
}: WriteComicTagsSettingsProps) {
  return (
    <FieldSet legend={translate('WriteMetadataToComicFiles')}>
      <FormRow>
        <FormLabel>{translate('TagComicFilesWithMetadata')}</FormLabel>
        <FormInputHelpText
          text={translate('WriteComicTagsHelpTextWarning')}
          isWarning={true}
        />
        <FormInput
          type={inputTypes.SELECT}
          name="writeComicTags"
          values={writeComicTagsOptions}
          onChange={onInputChange}
          {...writeComicTags}
        />
      </FormRow>

      {writeComicTags.value === 'no' ? null : (
        <FormRow>
          <FormLabel>{translate('ComicTagFormat')}</FormLabel>
          <FormInputHelpText text={translate('ComicTagFormatHelpText')} />
          <FormInput
            type={inputTypes.SELECT}
            name="writeComicTagsFormat"
            values={writeComicTagsFormatOptions}
            onChange={onInputChange}
            {...writeComicTagsFormat}
          />
        </FormRow>
      )}

      <FormRow>
        <FormLabel>{translate('ScrubExistingTags')}</FormLabel>
        <FormInputHelpText text={translate('ScrubComicTagsHelpText')} />
        <FormInput
          type={inputTypes.CHECK}
          name="scrubComicTags"
          onChange={onInputChange}
          {...scrubComicTags}
        />
      </FormRow>
    </FieldSet>
  );
}

export default WriteComicTagsSettings;
